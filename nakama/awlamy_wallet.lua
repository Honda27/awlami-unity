-- awlamy_wallet.lua — محفظة اللاعب على السيرفر. المصدر الوحيد للرصيد.
-- العميل بيقرأ ويطلب؛ السيرفر هو اللي بيقرر ويمنح ويخصم.
--
-- التركيب: انسخ الملف ده لموديولات ناكاما (Modules) وأعد تشغيل السيرفر.
--   nakama/data/modules/awlamy_wallet.lua
--
-- الـRPCs:
--   awlamy_wallet_get        → {ok, balance}
--   awlamy_wallet_ad_reward  → {ok, granted, balance, err}
--   awlamy_wallet_spend      → {ok, balance, err}
--
-- 2027-01-02: الرصيد والـxp والليفل بقوا في نفس السجل (نفس الـkey) عشان
-- منح الليفل يبقى كتابة واحدة ذرّية: يا الرصيد والـxp بيتكتبوا مع بعض، يا ولا حاجة.
-- مفيش RPC جديد للـxp — العميل مش بيمنح، والدالة grant بتتنادى من السيرفر بس.

local nk = require("nakama")

local COLLECTION = "wallet"
local KEY_BALANCE = "balance"

local AD_REWARD = 50
local AD_COOLDOWN_SECONDS = 45
local AD_DAILY_CAP = 20

-- منحنى الليفل — نفس أرقام العميل بالحرف (ProgressionService.XpForLevel).
-- لو اتغيّر في C# لازم يتغيّر هنا في نفس الكوميت.
local MAX_LEVEL = 100
local COINS_PER_LEVEL = 25
local COINS_EVERY_FIFTH = 100

local function xp_for_level(n)
    if n >= MAX_LEVEL then return 0 end
    if n < 1 then n = 1 end
    return math.floor(100 * (n ^ 0.45) + 0.5)
end

-- إجمالي الـxp المطلوب عشان توصل level
local function level_for_total_xp(total)
    local lvl = 1
    local need = 0
    while lvl < MAX_LEVEL do
        need = need + xp_for_level(lvl)
        if total < need then return lvl end
        lvl = lvl + 1
    end
    return MAX_LEVEL
end

local function read_state(user_id)
    local rows = nk.storage_read({ { collection = COLLECTION, key = KEY_BALANCE, user_id = user_id } })
    if rows == nil or #rows == 0 then
        return {}, nil
    end
    return (rows[1].value or {}), rows[1].version
end

local function read_balance(user_id)
    local v = read_state(user_id)
    return tonumber(v.balance) or 0
end

-- كتابة بتفاؤل النسخة: لو حد كتب قبلنا، النسخة القديمة بترفض وبنجرب تاني
local function write_state(user_id, value, version)
    local ok = pcall(function()
        nk.storage_write({ {
            collection = COLLECTION,
            key = KEY_BALANCE,
            user_id = user_id,
            value = value,
            version = version,
        } }, true)
    end)
    return ok
end

-- delta: حركة الرصيد. xp_delta (اختياري): خبرة جديدة.
-- لو xp_delta اتبعت، الليفل بيتحسب على السيرفر والعملات بتتمنح في نفس الكتابة.
local function apply_delta(user_id, delta, meta, xp_delta)
    for attempt = 1, 5 do
        local value, version = read_state(user_id)
        local balance = tonumber(value.balance) or 0
        local next_balance = balance + delta
        if next_balance < 0 then
            return nil, "الرصيد مش كفاية"
        end

        local next_value = {}
        for k, v in pairs(value) do next_value[k] = v end
        if meta ~= nil then
            for k, v in pairs(meta) do next_value[k] = v end
        end
        next_value.balance = next_balance

        local granted = 0
        if xp_delta ~= nil then
            local xp_add = tonumber(xp_delta) or 0
            if xp_add > 0 then
                local total_xp = (tonumber(value.xp) or 0) + xp_add
                local new_level = level_for_total_xp(total_xp)
                local paid_level = tonumber(value.paid_level) or 1
                for lvl = paid_level + 1, new_level do
                    granted = granted + COINS_PER_LEVEL
                    if lvl % 5 == 0 then granted = granted + COINS_EVERY_FIFTH end
                end
                next_value.xp = total_xp
                next_value.paid_level = new_level
                next_balance = next_balance + granted
                next_value.balance = next_balance
            end
        end

        if write_state(user_id, next_value, version) then
            return next_balance, nil, granted
        end
    end
    return nil, "تعارض في الكتابة"
end

-- ── قراءة ────────────────────────────────────────────────────────────
local function wallet_get(context, payload)
    local v = read_state(context.user_id)
    local xp = tonumber(v.xp) or 0
    local level = level_for_total_xp(xp)
    return nk.json_encode({ ok = true, balance = tonumber(v.balance) or 0, xp = xp, level = level })
end

-- ── مكافأة إعلان ─────────────────────────────────────────────────────
-- السيرفر بيتحقق من: مفيش طلبين في نفس اللحظة (cooldown)، وسقف يومي.
-- ده بيمنع العميل المعدّل إنه يمنح نفسه بلا حدود. إثبات إن الإعلان اتشاف
-- فعلاً محتاج توقيع AdMob SSV (server-side verification) — لحد ما يتحط،
-- السيرفر بيمنح مرة كل ٤٥ ثانية وبسقف يومي.
local function wallet_ad_reward(context, payload)
    local v = read_state(context.user_id)
    local balance = tonumber(v.balance) or 0

    local now = os.time()
    local last = tonumber(v.last_ad_at) or 0
    if now - last < AD_COOLDOWN_SECONDS then
        return nk.json_encode({ ok = false, err = "استنى شوية قبل المكافأة الجاية", balance = balance })
    end

    local day = os.date("!%Y-%m-%d", now)
    local daily = tonumber(v.ad_day_count) or 0
    if v.ad_day ~= day then daily = 0 end
    if daily >= AD_DAILY_CAP then
        return nk.json_encode({ ok = false, err = "وصلت سقف مكافآت النهاردة", balance = balance })
    end

    local next_balance, err = apply_delta(context.user_id, AD_REWARD, {
        last_ad_at = now,
        ad_day = day,
        ad_day_count = daily + 1,
    })
    if next_balance == nil then
        return nk.json_encode({ ok = false, err = err or "فشل", balance = balance })
    end

    nk.logger_info(string.format("wallet ad_reward user=%s granted=%d balance=%d", context.user_id, AD_REWARD, next_balance))
    return nk.json_encode({ ok = true, granted = AD_REWARD, balance = next_balance })
end

-- ── صرف ──────────────────────────────────────────────────────────────
-- قائمة الأسعار على السيرفر. العميل بيبعت اسم الحاجة بس، والسعر من هنا.
-- أي عميل معدّل يبعت مبلغ من عنده بيتم تجاهله تماماً.
local PRICES = {
    ["plate"]       = 25,
    ["ammo_small"]  = 10,
    ["medkit"]      = 40,
    ["skin_common"] = 100,
}

local function wallet_spend(context, payload)
    local data = nk.json_decode(payload or "{}")
    local item = tostring(data.item or "")
    local qty = math.max(1, math.floor(tonumber(data.qty) or 1))

    local unit = PRICES[item]
    if unit == nil then
        return nk.json_encode({ ok = false, err = "حاجة مش معروفة: " .. item, balance = read_balance(context.user_id) })
    end

    local amount = unit * qty
    if amount <= 0 then
        return nk.json_encode({ ok = false, err = "سعر غير صالح", balance = read_balance(context.user_id) })
    end

    local next_balance, err = apply_delta(context.user_id, -amount, { last_spend_at = os.time() })
    if next_balance == nil then
        return nk.json_encode({ ok = false, err = err or "مرفوض", balance = read_balance(context.user_id) })
    end

    nk.logger_info(string.format("wallet spend user=%s item=%s qty=%d amount=%d balance=%d",
        context.user_id, item, qty, amount, next_balance))
    return nk.json_encode({ ok = true, balance = next_balance })
end

-- التسجيل مرة واحدة بس: الموديول بيتحمّل من ناكاما، وبيتحمّل تاني بـrequire من
-- awlamy_score.lua — تسجيل مكرر بيرمي «rpc already registered» ويوقف الموديول.
if _G.__awlamy_wallet_registered ~= true then
    _G.__awlamy_wallet_registered = true
    nk.register_rpc(wallet_get, "awlamy_wallet_get")
    nk.register_rpc(wallet_ad_reward, "awlamy_wallet_ad_reward")
    nk.register_rpc(wallet_spend, "awlamy_wallet_spend")
end

-- ── إحياء بالإعلان ───────────────────────────────────────────────────
-- إحياء واحد لكل ماتش، وبعد ٣٠ ثانية على الأقل من آخر إحياء.
-- القرار على السيرفر: عميل معدّل يقدر ينادي ForceRevive محلي، بس السيرفر
-- مش هيسجّل ولا هيمنح، فالحالة الحقيقية بتفضل على السيرفر.
local REVIVE_COLLECTION = "revive"
local REVIVE_COOLDOWN_SECONDS = 30

local function revive_ad(context, payload)
    local data = nk.json_decode(payload or "{}")
    local match_id = tostring(data.matchId or "")
    if match_id == "" then
        return nk.json_encode({ ok = false, err = "مفيش معرّف ماتش" })
    end

    local key = "m_" .. match_id
    local rows = nk.storage_read({ { collection = REVIVE_COLLECTION, key = key, user_id = context.user_id } })
    local v = (rows ~= nil and #rows > 0) and (rows[1].value or {}) or {}
    local now = os.time()

    if v.used == true then
        return nk.json_encode({ ok = false, err = "استخدمت الإحياء في الماتش ده" })
    end
    local last = tonumber(v.last_at) or 0
    if now - last < REVIVE_COOLDOWN_SECONDS then
        return nk.json_encode({ ok = false, err = "استنى شوية" })
    end

    nk.storage_write({ {
        collection = REVIVE_COLLECTION,
        key = key,
        user_id = context.user_id,
        value = { used = true, last_at = now },
    } }, true)

    nk.logger_info(string.format("revive ad user=%s match=%s", context.user_id, match_id))
    return nk.json_encode({ ok = true })
end

if _G.__awlamy_wallet_revive_registered ~= true then
    _G.__awlamy_wallet_revive_registered = true
    nk.register_rpc(revive_ad, "awlamy_revive_ad")
end

-- للاستخدام من موديولات تانية على السيرفر (awlamy_score). مفيش RPC بيوصل هنا.
return { apply_delta = apply_delta, level_for_total_xp = level_for_total_xp }
