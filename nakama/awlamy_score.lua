-- awlamy_score.lua — نتيجة الماتش وملف اللاعب على السيرفر. المُنادَى اللي العميل بيناديه.
-- العميل بيبلّغ؛ السيرفر هو اللي بيتحقق ويكتب. أي عميل معدّل بيتبعت له رفض، مش رقم.
--
-- التركيب: nakama/data/modules/awlamy_score.lua مع awlamy_wallet.lua، وأعد تشغيل السيرفر.
--
-- الـRPCs:
--   awlamy_score_report  → {ok, score, kills, deaths, matches, won, err}
--   awlamy_profile_save  → {ok, err}
--
-- قاعدة الصلاحية (بعد مراجعة ٢ يناير): ملف البروفايل permission_write = 0.
-- يعني **مفيش كتابة من العميل خالص** — لا للنتيجة ولا لاسم اللاعب. الكتابة كلها من هنا.
-- الاسم بيتغير عن طريق awlamy_profile_save، والنقاط عن طريق awlamy_score_report، ومفيش مسار تالت.

local nk = require("nakama")

local COLLECTION = "player"
local KEY_PROFILE = "profile"
local COLLECTION_MATCH = "match_log"

-- 2027-01-02: الـxp بيتحسب على السيرفر من النتيجة اللي السيرفر سجّلها بنفسه.
-- العميل مش بيبعت xp ولا ليفل — بيبعت نفس اللي كان بيبعته (score/kills/won).
-- الأرقام دي مطابقة لـFeel/ProgressionHooks.cs في العميل: ٢٥ للقتلة، ٣٠٠ للفوز.
local wallet_ok, wallet = pcall(require, "awlamy_wallet")
if not wallet_ok then
    nk.logger_info("score warn: awlamy_wallet مش محمّل :: " .. tostring(wallet))
    wallet = nil
end

local KILL_XP = 25
local WIN_XP = 300

local LEADERBOARD_ID = "awlamy_global"

-- سقوف التحقق. مش أرقام توازن — دي حدود فيزيائية.
local MAX_KILLS = 99
local MAX_DEATHS = 1
local MAX_SCORE = 100000
local MIN_PLACE = 1
local MAX_PLACE = 100
local MAX_MINUTES = 30
-- سقف الـxp في الماتش الواحد. أقصى ماتش مشروع في Feel/ProgressionHooks = ٧٠٤
-- (مكان ١ + ١٨ دقيقة + ٥ قتلات + فوز). ٨٠٠ بيسيب هامش ومايسمحش بماتش مفتعل.
local MAX_XP_PER_MATCH = 800
local PLACE_XP = 15     -- (10 - place) × 15، والأرضية صفر
local MINUTE_XP = 8     -- دقيقة حياة × 8

local function xp_for_match(kills, won, place, minutes)
    local place_part = (10 - place) * PLACE_XP
    if place_part < 0 then place_part = 0 end
    local xp = place_part + minutes * MINUTE_XP + kills * KILL_XP
    if won then xp = xp + WIN_XP end
    if xp > MAX_XP_PER_MATCH then xp = MAX_XP_PER_MATCH end
    return xp
end
local MIN_REPORT_GAP_SECONDS = 30
local MAX_NAME_LEN = 24

-- عدّ وتقطيع بالحرف مش بالبايت. العربي حرفين في UTF-8، والقص بالبايت
-- بيطلع نص تالف لو قطع في نص حرف — والنص التالف ده بيتخزن في الترتيب.
local function utf8_len(s)
    local n = 0
    for i = 1, #s do
        local b = string.byte(s, i)
        if b < 0x80 or b >= 0xC0 then n = n + 1 end
    end
    return n
end

local function utf8_cut(s, max_chars)
    local n = 0
    for i = 1, #s do
        local b = string.byte(s, i)
        if b < 0x80 or b >= 0xC0 then
            if n == max_chars then return string.sub(s, 1, i - 1) end
            n = n + 1
        end
    end
    return s
end

local function clamp_int(v, lo, hi)
    v = math.floor(tonumber(v) or 0)
    if v < lo then return lo end
    if v > hi then return hi end
    return v
end

local function read_profile(user_id)
    local rows = nk.storage_read({ { collection = COLLECTION, key = KEY_PROFILE, user_id = user_id } })
    if rows == nil or #rows == 0 then return nil, nil end
    return rows[1].value or {}, rows[1].version
end

-- ── تقرير الماتش ────────────────────────────────────────────────────
local function score_report(context, payload)
    local uid = context.user_id
    if uid == nil then return nk.json_encode({ ok = false, err = "مفيش مستخدم" }) end

    local data = nk.json_decode(payload or "{}")
    if data == nil then return nk.json_encode({ ok = false, err = "رد مش مقروء" }) end

    local kills  = clamp_int(data.kills, 0, MAX_KILLS)
    local deaths = clamp_int(data.deaths, 0, MAX_DEATHS)
    local score  = clamp_int(data.score, 0, MAX_SCORE)
    local won    = (data.won == true)
    local match_id = tostring(data.matchId or "")

    local profile, version = read_profile(uid)
    profile = profile or {}

    -- المكان والدقايق: برّه المدى = الماتش كله مرفوض، مش بيتقص.
    local place = tonumber(data.place)
    local minutes = tonumber(data.minutes)
    if place == nil or minutes == nil then
        nk.logger_info(string.format("score reject user=%s reason=missing_place_or_minutes", uid))
        return nk.json_encode({ ok = false, err = "تقرير الماتش ناقص المكان أو الدقايق", score = tonumber(profile.TotalScore) or 0 })
    end
    place = math.floor(place); minutes = math.floor(minutes)
    if place < MIN_PLACE or place > MAX_PLACE or minutes < 0 or minutes > MAX_MINUTES then
        nk.logger_info(string.format("score reject user=%s reason=range place=%s minutes=%s", uid, tostring(place), tostring(minutes)))
        return nk.json_encode({ ok = false, err = "المكان أو الدقايق برّه المدى", score = tonumber(profile.TotalScore) or 0 })
    end
    -- الحماية الأولى: رقم الماتش. مفتاح في match_log — نفس الماتش مايتسجلش مرتين.
    if match_id ~= "" then
        local seen = nk.storage_read({ { collection = COLLECTION_MATCH, key = match_id, user_id = uid } })
        if seen ~= nil and #seen > 0 then
            nk.logger_info(string.format("score reject user=%s reason=dup match=%s", uid, match_id))
            return nk.json_encode({ ok = false, err = "الماتش ده اتسجل قبل كده", score = tonumber(profile.TotalScore) or 0 })
        end
    end

    -- الحماية التانية: الفاصل الزمني — **دايمًا**، مش بس لما matchId فاضي.
    -- قبل التعديل ده، عميل معدّل كان يقدر يبعت matchId جديد كل مرة ويضيف السقف كل رسالة.
    local now = os.time()
    local last = tonumber(profile.last_match_at) or 0
    if now - last < MIN_REPORT_GAP_SECONDS then
        nk.logger_info(string.format("score reject user=%s reason=rate gap=%d", uid, now - last))
        return nk.json_encode({ ok = false, err = "تقرير قبل معاده", score = tonumber(profile.TotalScore) or 0 })
    end
    local total_score  = (tonumber(profile.TotalScore) or 0) + score
    local total_kills  = (tonumber(profile.TotalKills) or 0) + kills
    local total_deaths = (tonumber(profile.TotalDeaths) or 0) + deaths
    local matches      = (tonumber(profile.MatchesPlayed) or 0) + 1
    local wins         = (tonumber(profile.MatchesWon) or 0) + (won and 1 or 0)

    local value = {
        PlayerId = tostring(profile.PlayerId or uid),
        PlayerName = tostring(profile.PlayerName or (context.username or "لاعب")),
        TotalScore = total_score,
        TotalKills = total_kills,
        TotalDeaths = total_deaths,
        MatchesPlayed = matches,
        MatchesWon = wins,
        last_match_at = now,
    }

    local wrote = pcall(function()
        nk.storage_write({ {
            collection = COLLECTION,
            key = KEY_PROFILE,
            user_id = uid,
            value = value,
            version = version,          -- تفاؤل النسخة: تعارض = رفض، مش دهس
            permission_read = 1,        -- اللاعب يقرا ملفه
            permission_write = 0,       -- ومفيش كتابة من العميل — لا نتيجة ولا اسم
        } }, true)
    end)

    if not wrote then
        nk.logger_info(string.format("score reject user=%s reason=version_conflict", uid))
        return nk.json_encode({ ok = false, err = "تعارض في الكتابة، جرّب تاني", score = total_score })
    end

    if match_id ~= "" then
        pcall(function()
            nk.storage_write({ {
                collection = COLLECTION_MATCH,
                key = match_id,
                user_id = uid,
                value = { kills = kills, deaths = deaths, score = score, won = won, place = place, minutes = minutes, xp = xp_for_match(kills, won, place, minutes), at = now },
                permission_read = 0,
                permission_write = 0,
            } })
        end)
    end

    pcall(function()
        nk.leaderboard_create(LEADERBOARD_ID, false, "desc", "best", nil, {})
    end)
    pcall(function()
        nk.leaderboard_record_write(LEADERBOARD_ID, { {
            owner_id = uid,
            username = value.PlayerName,
            score = total_score,
            subscore = total_kills,
            metadata = nk.json_encode({ kills = total_kills }),
        } })
    end)

    -- منح الـxp بعد ما النتيجة اتسجلت — السيرفر بيحسب الليفل والعملات بنفسه
    local xp = xp_for_match(kills, won, place, minutes)
    if wallet ~= nil and xp > 0 then
        local balance, werr, granted = wallet.apply_delta(uid, 0, { last_xp_at = now }, xp)
        if balance == nil then
            nk.logger_info(string.format("score xp_fail user=%s err=%s", uid, tostring(werr)))
        else
            nk.logger_info(string.format("score xp user=%s xp=%d granted=%d balance=%d", uid, xp, granted or 0, balance))
        end
    end

    nk.logger_info(string.format(
        "score ok user=%s match=%s kills=%d deaths=%d score=%d total=%d matches=%d won=%s",
        uid, match_id, kills, deaths, score, total_score, matches, tostring(won)))

    return nk.json_encode({
        ok = true,
        score = total_score,
        kills = total_kills,
        deaths = total_deaths,
        matches = matches,
        won = won,
    })
end

-- ── حفظ اسم اللاعب ──────────────────────────────────────────────────
-- المسار الوحيد لتغيير الاسم. بياخد الاسم بس، وأي حقل تاني في الرد بيتم تجاهله تمامًا.
local function profile_save(context, payload)
    local uid = context.user_id
    if uid == nil then return nk.json_encode({ ok = false, err = "مفيش مستخدم" }) end

    local data = nk.json_decode(payload or "{}")
    if data == nil then return nk.json_encode({ ok = false, err = "رد مش مقروء" }) end

    local name = tostring(data.playerName or "")
    name = name:gsub("^%s+", ""):gsub("%s+$", "")
    if utf8_len(name) == 0 then return nk.json_encode({ ok = false, err = "الاسم فاضي" }) end
    -- ٢٤ **حرف**، والقطع على حدود الحرف. قبل كده كان ٢٤ بايت = ١٢ حرف عربي،
    -- والقص كان ممكن يقطع نص حرف فيطلع نص تالف يتخزن في الترتيب.
    if utf8_len(name) > MAX_NAME_LEN then name = utf8_cut(name, MAX_NAME_LEN) end

    local profile, version = read_profile(uid)
    profile = profile or {}

    local value = {
        PlayerId = tostring(profile.PlayerId or uid),
        PlayerName = name,
        TotalScore = tonumber(profile.TotalScore) or 0,      -- أرقام السيرفر زي ما هي، مش من العميل
        TotalKills = tonumber(profile.TotalKills) or 0,
        TotalDeaths = tonumber(profile.TotalDeaths) or 0,
        MatchesPlayed = tonumber(profile.MatchesPlayed) or 0,
        MatchesWon = tonumber(profile.MatchesWon) or 0,
        last_match_at = tonumber(profile.last_match_at) or 0,
    }

    local wrote = pcall(function()
        nk.storage_write({ {
            collection = COLLECTION,
            key = KEY_PROFILE,
            user_id = uid,
            value = value,
            version = version,
            permission_read = 1,
            permission_write = 0,
        } }, true)
    end)

    if not wrote then
        return nk.json_encode({ ok = false, err = "تعارض في الكتابة، جرّب تاني" })
    end

    nk.logger_info(string.format("profile save user=%s name_chars=%d bytes=%d", uid, utf8_len(name), #name))
    return nk.json_encode({ ok = true })
end

nk.register_rpc(score_report, "awlamy_score_report")
nk.register_rpc(profile_save, "awlamy_profile_save")
