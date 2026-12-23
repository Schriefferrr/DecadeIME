-- 十年输入法：为常用口语和专业短语补上真实候选。
-- 这些短语在基础词库中可能缺失，pin_cand_filter 只能重排已有候选，
-- 因此由独立翻译器按精确拼音生成候选，再由英文短译过滤器附加短译。
local M = {}
local phrases = nil

local function script_path()
    local info = debug.getinfo(1, 'S')
    local source = info and info.source or ''
    if source:sub(1, 1) == '@' then return source:sub(2) end
    return source
end

local function load_phrases()
    if phrases then return phrases end
    phrases = {}
    local directory = script_path():match('^(.*)[/\\][^/\\]+$')
    local file_path = directory and (directory .. '/decade_en_phrases.tsv')
    if not file_path then return phrases end
    local file = io.open(file_path, 'r')
    if not file then return phrases end
    for line in file:lines() do
        local key, value = line:match('^([^\t]+)\t(.+)$')
        if key and value then phrases[key:lower():gsub('%s+', '')] = value end
    end
    file:close()
    return phrases
end

function M.init(env)
    env.phrases = load_phrases()
    M.phrases = env.phrases
end

function M.func(input, seg, env)
    local key = input:lower():gsub('%s+', '')
    local text = (env.phrases or M.phrases)[key]
    if not text then return end
    local cand = Candidate('decade_phrase', seg.start, seg._end, text, '')
    cand.quality = 100
    yield(cand)
end

return M
