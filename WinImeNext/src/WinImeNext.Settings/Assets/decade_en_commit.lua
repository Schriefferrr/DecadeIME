-- 十年输入法：在输入模式处理器之前提交当前候选的英文短译。
-- 此处理器只响应设置中的英文上屏快捷键，不修改 ascii_mode。
local M = {}
local data = require('decade_en_gloss_data')
local MAX_GLOSS_LENGTH = 42

function M.init(env)
    env.commit_shortcut =
        env.engine.schema.config:get_string('decade_en_gloss/commit_shortcut') or ''
    env.dictionary = data.load()
    env.swallow_control = false
end

function M.func(key, env)
    local representation = key:repr()
    local is_control =
        representation:match('^Control_[LR]$') ~= nil or
        representation:match('^Control%+Control_[LR]$') ~= nil
    if env.swallow_control and is_control then
        env.swallow_control = false
        return 1
    end
    if key:release() then
        return 2
    end
    if env.commit_shortcut == '' or representation ~= env.commit_shortcut then
        return 2
    end

    local context = env.engine.context
    if not context:has_menu() then return 2 end
    env.swallow_control = representation:match('^Control%+') ~= nil
    local candidate = context:get_selected_candidate()
    if not candidate then
        return 1
    end

    local gloss = env.dictionary[candidate.text] or candidate.comment or ''
    if gloss == '' then gloss = data.get_dynamic(candidate.text) end
    if gloss == '' then
        data.request(candidate.text, candidate.text, true)
        -- The worker normally answers in well under a second. Wait briefly
        -- without changing ascii_mode; if it is unavailable, swallow the
        -- shortcut and let the user continue typing.
        local deadline = os.clock() + 0.20
        while gloss == '' and os.clock() < deadline do
            gloss = data.get_dynamic(candidate.text)
        end
    end
    if #gloss > MAX_GLOSS_LENGTH then gloss = '' end
    if gloss ~= '' then
        env.engine:commit_text(gloss)
        context:clear()
    end

    -- Even a rare missing gloss must not fall through to ascii_composer and
    -- silently turn the input method into English mode.
    return 1
end

return M
