-- 十年输入法：为最终候选附加离线英语短译，不拦截按键。
-- Base data: CC-CEDICT (CC BY-SA 4.0, https://cc-cedict.org/), edited and supplemented.
local M = {}
local data = require('decade_en_gloss_data')
local MAX_GLOSS_LENGTH = 42
local WEAK_GLOSS = {
    '^a ', '^an ', '^the ', '^to ', '^of ', '^in ', '^for ', '^used ',
    '^variant ', '^surname ', '^fig%.', '^lit%.'
}

local function is_weak(value)
    for _, pattern in ipairs(WEAK_GLOSS) do
        if value:match(pattern) then return true end
    end
    return false
end

function M.init(env)
    env.enabled = env.engine.schema.config:get_bool('decade_en_gloss/enabled')
    if env.enabled == nil then env.enabled = true end
    M.enabled = env.enabled
    env.dictionary = data.load()
end

function M.func(input, env)
    local enabled = env.enabled
    if enabled == nil then enabled = M.enabled end
    if enabled == nil then enabled = true end
    data.refresh_dynamic()
    for cand in input:iter() do
        local gloss = ''
        if enabled then
            gloss = (env.dictionary or data.load())[cand.text] or ''
            if gloss == '' then gloss = data.get_dynamic(cand.text) end
            if gloss == '' and cand.text then data.request(cand.text, cand.text) end
            if cand.comment and cand.comment ~= '' and
                (gloss == '' or is_weak(gloss)) then
                gloss = cand.comment
            end
        end
        if #gloss > MAX_GLOSS_LENGTH then gloss = '' end
        -- Keep the gloss available to commit_comment even while the visible
        -- comment is switched off. Weasel hides it with transparent colors.
        -- Mutating get_genuine().comment is not reliable in current librime:
        -- later filters can rebuild the genuine candidate and drop the value.
        -- A shadow candidate carries the gloss through the final pipeline.
        yield(ShadowCandidate(cand, cand.type, cand.text, gloss))
    end
end

return M
