-- 十年输入法：仅转发 Rime 的中英文模式变化，不处理或拦截按键。
local M = {}

local function state_path()
    local api = rawget(_G, 'rime_api')
    if not api then
        local ok, loaded = pcall(require, 'rime_api')
        if ok then api = loaded end
    end
    if api and api.get_user_data_dir then
        return api:get_user_data_dir() .. '\\decade-ime-mode-state.txt'
    end
    return nil
end

local function publish(context)
    local path = state_path()
    if not path then return end
    local mode = context:get_option('ascii_mode') and 'english' or 'chinese'
    local file = io.open(path, 'w')
    if not file then return end
    file:setvbuf('no')
    file:write(mode, '\n', tostring(os.time()), '\n', tostring(math.random()), '\n')
    file:close()
end

local function current_mode(context)
    return context:get_option('ascii_mode') and 'english' or 'chinese'
end

function M.init(env)
    -- This is a process baseline, not a user-visible mode switch. Do not write
    -- a state file here: every new Weasel session initializes a processor and
    -- would otherwise replay a spurious Chinese/English overlay.
    env.last_mode = current_mode(env.engine.context)
    env.mode_changed = env.engine.context.option_update_notifier:connect(
        function(context, option)
            if option ~= 'ascii_mode' then return end
            local mode = current_mode(context)
            if mode == env.last_mode then return end
            env.last_mode = mode
            publish(context)
        end)
end

function M.func(key, env)
    return 2
end

function M.fini(env)
    if env.mode_changed then env.mode_changed:disconnect() end
end

return M
