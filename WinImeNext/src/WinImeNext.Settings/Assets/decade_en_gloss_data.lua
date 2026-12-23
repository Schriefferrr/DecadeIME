-- 十年输入法：候选词英文短译词库的共享只读缓存。
-- Base data: CC-CEDICT (CC BY-SA 4.0, https://cc-cedict.org/), edited and supplemented.
local M = {}
local dictionary = nil
local dynamic_dictionary = {}
local dynamic_revision = -1
local requested = {}

local function script_path()
    local info = debug.getinfo(1, 'S')
    local source = info and info.source or ''
    if source:sub(1, 1) == '@' then return source:sub(2) end
    return source
end

function M.load()
    if dictionary then return dictionary end
    dictionary = {}
    local directory = script_path():match('^(.*)[/\\][^/\\]+$')
    local file_path = directory and (directory .. '/decade_en_gloss.tsv')
    if not file_path then return dictionary end
    local file = io.open(file_path, 'r')
    if not file then return dictionary end
    for line in file:lines() do
        local key, value = line:match('^([^\t]+)\t(.+)$')
        if key and value then dictionary[key] = value end
    end
    file:close()
    return dictionary
end

local function state_directory()
    local api = rawget(_G, 'rime_api')
    if not api then
        local ok, loaded = pcall(require, 'rime_api')
        if ok then api = loaded end
    end
    if api and api.get_user_data_dir then
        return api:get_user_data_dir()
    end
    local directory = script_path():match('^(.*)[/\\][^/\\]+$')
    return directory
end

function M.refresh_dynamic()
    local directory = state_directory()
    if not directory then return end
    local revision_path = directory .. '/decade-en-cache.rev'
    local revision = 0
    local rf = io.open(revision_path, 'r')
    if rf then
        revision = tonumber(rf:read('*l')) or 0
        rf:close()
    end
    if revision == dynamic_revision and revision > 0 then return end
    if revision <= 0 then
        dynamic_dictionary = {}
        return
    end
    dynamic_revision = revision
    dynamic_dictionary = {}
    local cache = io.open(directory .. '/decade-en-cache.tsv', 'r')
    if not cache then return end
    for line in cache:lines() do
        local key, value = line:match('^([^\t]+)\t(.+)$')
        if key and value then dynamic_dictionary[key] = value end
    end
    cache:close()
end

function M.get_dynamic(key)
    M.refresh_dynamic()
    return dynamic_dictionary[key] or ''
end

function M.request(key, text, force)
    local directory = state_directory()
    if not directory then return end
    key = (key or ''):gsub('[\r\n\t]', ' '):gsub('^%s+', ''):gsub('%s+$', '')
    text = (text or ''):gsub('[\r\n\t]', ' '):gsub('^%s+', ''):gsub('%s+$', '')
    if key == '' or text == '' then return end
    if requested[key] and not force then return end
    requested[key] = true
    local path = directory .. '/decade-en-queue.tsv'
    local file = io.open(path, 'a')
    if not file then return end
    file:setvbuf('no')
    file:write(key, '\t', text, '\n')
    file:close()
end

return M
