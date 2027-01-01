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

local nk = require("nakama")

local COLLECTION = "wallet"
local KEY_BALANCE = "balance"

local AD_REWARD = 50
local AD_COOLDOWN_SECONDS = 45
local AD_DAILY_CAP = 20

local function read_balance(user_id)
    local rows = nk.storage_read({ { collection = COLLECTION, key = KEY_BALANCE, user_id = user_id } })
    if rows == nil or #rows == 0 then
        return 0, nil
    end
    local v = rows[1].value or {}
    return tonumber(v.balance) or 0, rows[1].version
end

-- كتابة بتفاؤل النسخة: لو حد كتب قبلنا، النسخة القديمة بترفض وبنجرب تاني
local function write_balance(user_id, balance, version, meta)
    local value = { balance = balance }
    if meta ~= nil then
        for k, v in pairs(meta) do value[k] = v end
    end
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

local function apply_delta(user_id, delta, meta)
    for attempt = 1, 5 do
        local balance, version = read_balance(user_id)
        local next_balance = balance + delta
        if next_balance < 0 then
            return nil, "الرصيد مش كفاية"
        end
        if write_balance(user_id, next_balance, version, meta) then
            return next_balance
        end
    end
    return nil, "تعارض في الكتابة"
end

-- ── قراءة ────────────────────────────────────────────────────────────
local function wallet_get(context, payload)
    local balance = read_balance(context.user_id)
    return nk.json_encode({ ok = true, balance = balance })
end

-- ── مكافأة إعلان ─────────────────────────────────────────────────────
-- السيرفر بيتحقق من: مفيش طلبين في نفس اللحظة (cooldown)، وسقف يومي.
-- ده بيمنع العميل المعدّل إنه يمنح نفسه بلا حدود. إثبات إن الإعلان اتشاف
-- فعلاً محتاج توقيع AdMob SSV (server-side verification) — لحد ما يتحط،
-- السيرفر بيمنح مرة كل ٤٥ ثانية وبسقف يومي.
local function wallet_ad_reward(context, payload)
    local balance, version = read_balance(context.user_id)
    local rows = nk.storage_read({ { collection = COLLECTION, key = KEY_BALANCE, user_id = context.user_id } })
    local v = (rows ~= nil and #rows > 0) and (rows[1].value or {}) or {}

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

nk.register_rpc(wallet_get, "awlamy_wallet_get")
nk.register_rpc(wallet_ad_reward, "awlamy_wallet_ad_reward")
nk.register_rpc(wallet_spend, "awlamy_wallet_spend")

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

nk.register_rpc(revive_ad, "awlamy_revive_ad")
