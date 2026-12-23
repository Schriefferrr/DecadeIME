param(
    [string]$CedictArchive = '',
    [string]$RimeDictionaryDirectory = '',
    [string]$OutputPath = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$repo = Split-Path -Parent $root
if (-not $CedictArchive) {
    $CedictArchive = Join-Path $repo 'artifacts\downloads\cedict_1_0_ts_utf-8_mdbg.txt.gz'
}
if (-not $RimeDictionaryDirectory) {
    $RimeDictionaryDirectory = Join-Path $env:APPDATA 'Rime\cn_dicts'
}
if (-not $OutputPath) {
    $OutputPath = Join-Path $root 'src\WinImeNext.Settings\Assets\decade_en_gloss.tsv'
}

# Curated conversational and professional expressions. These override
# dictionary output because CC-CEDICT often leads with a less useful sense.
$overrides = @{
    # Curated daily conversation phrases.
    '你好吗' = 'how are you?'
    '不同意' = 'don''t agree'
    '我冷了' = 'I''m cold'
    '我饿了' = 'I''m hungry'
    '我渴了' = 'I''m thirsty'
    '我困了' = 'I''m sleepy'
    '我好' = 'I am'
    '妈蛋' = 'damn it'
    '买当' = 'buy at McDonald''s'
    '喝水' = 'drink water'
    '喝茶' = 'drink tea'
    '换衣服' = 'change clothes'
    '放学' = 'school is over'
    '休假' = 'take time off'
    '出差' = 'go on a business trip'
    '到家' = 'get home'
    '这是' = 'this is'
    '那是' = 'that is'
    '可不可以' = 'can I?'
    '行不行' = 'is that okay?'
    '要不要' = 'do you want to?'
    '能不能' = 'can you?'
    '会不会' = 'can you?'
    '好不好' = 'is that okay?'
    '对不对' = 'is that right?'
    '有没有' = 'is there any?'
    '是不是' = 'is it?'
    '什么时候' = 'when'
    '怎么办' = 'what should I do?'
    '怎么回事' = 'what happened?'
    '我明白了' = 'I understand'
    '我不明白' = 'I don''t understand'
    '我同意' = 'I agree'
    '我要这个' = 'I want this'
    '我要喝茶' = 'I want tea'
    '我要喝水' = 'I want water'
    '我要吃饭' = 'I want to eat'
    '我要回家' = 'I want to go home'
    '请帮我' = 'please help me'
    '帮我一下' = 'give me a hand'
    '给我' = 'give me'
    '好的' = 'okay'
    '当然' = 'of course'
    '请问' = 'excuse me'
    '您好' = 'hello'
    '早上好' = 'good morning'
    '晚上好' = 'good evening'
    '晚安' = 'good night'
    '再见' = 'goodbye'
    '谢谢' = 'thanks'
    '没关系' = 'it''s okay'
    '不好意思' = 'sorry'
    '对不起' = 'I''m sorry'
    '打包' = 'to go'
    '便宜一点' = 'a little cheaper'
    '太贵了' = 'it''s too expensive'
    '慢一点' = 'slow down'
    '快一点' = 'faster'
    '再说一遍' = 'say that again'
    '什么意思' = 'what does it mean?'
    '看情况' = 'it depends'
    '不一定' = 'not necessarily'
    '有可能' = 'possible'
    '上班' = 'go to work'
    '下班' = 'get off work'
    '开工' = 'start work'
    '加班' = 'work overtime'
    '迟到' = 'be late'
    '早退' = 'leave early'
    '请假' = 'take leave'
    '逛街' = 'go shopping'
    '旅游' = 'travel'
    '回家' = 'go home'
    '出门' = 'go out'
    '进去' = 'go in'
    '出去' = 'go out'
    '上楼' = 'go upstairs'
    '下楼' = 'go downstairs'
    '左边' = 'left side'
    '右边' = 'right side'
    '前面' = 'in front'
    '后面' = 'behind'
    '里面' = 'inside'
    '外面' = 'outside'
    '上面' = 'above'
    '下面' = 'below'
    '中间' = 'in the middle'
    '附近' = 'nearby'
    '远处' = 'in the distance'
    '这里' = 'here'
    '那里' = 'there'
    '这边' = 'this way'
    '那边' = 'that way'
    '这样' = 'like this'
    '那样' = 'like that'
    '怎么样' = 'how is it?'
    '为什么' = 'why'
    '多少钱' = 'how much is it?'
    '睡觉' = 'sleep'
    '起床' = 'get up'
    '洗澡' = 'take a shower'
    '刷牙' = 'brush your teeth'
    '最近怎么样' = 'how have you been?'
    '不用了' = 'no need'
    '想去' = 'want to go'
    '这是什么' = 'what is this?'
    '天气很好' = 'the weather is nice'
    '今天很热' = 'it''s hot today'
    '我很累' = 'I''m tired'
    '我很忙' = 'I''m busy'
    '很好吃' = 'delicious'
    '很好看' = 'looks great'
    '很好玩' = 'a lot of fun'
    '早睡' = 'go to bed early'
    # Common words and practical daily/professional expressions. Keep each
    # answer to a single natural word or short phrase.
    '速度' = 'speed'
    '时代' = 'era'
    '药品' = 'medicine'; '药店' = 'pharmacy'; '药房' = 'pharmacy'; '药物' = 'medicine'
    '疾病' = 'disease'; '病人' = 'patient'; '症状' = 'symptom'; '诊断' = 'diagnosis'
    '医疗' = 'medical care'; '体检' = 'checkup'; '保险' = 'insurance'; '预约' = 'appointment'
    '挂号' = 'register'; '处方' = 'prescription'; '疫苗' = 'vaccine'; '营养' = 'nutrition'
    '锻炼' = 'exercise'; '睡眠' = 'sleep'; '休息' = 'rest'; '疼痛' = 'pain'
    '过敏' = 'allergy'; '感冒' = 'cold'; '发烧' = 'fever'; '咳嗽' = 'cough'
    '运动' = 'exercise'; '健康' = 'health'
    '治疗' = 'treatment'; '手术' = 'surgery'
    '预防' = 'prevention'
    '饮食' = 'diet'; '早餐' = 'breakfast'; '午餐' = 'lunch'; '晚餐' = 'dinner'
    '食物' = 'food'; '水果' = 'fruit'; '蔬菜' = 'vegetable'; '肉类' = 'meat'
    '鸡蛋' = 'egg'; '牛奶' = 'milk'; '面包' = 'bread'; '米饭' = 'rice'
    '面条' = 'noodles'; '咖啡' = 'coffee'; '啤酒' = 'beer'; '葡萄酒' = 'wine'
    '交通' = 'traffic'; '道路' = 'road'; '街道' = 'street'; '桥梁' = 'bridge'
    '地铁' = 'subway'; '公交' = 'bus'; '出租车' = 'taxi'; '航班' = 'flight'
    '旅行' = 'travel'; '假期' = 'vacation'; '周末' = 'weekend'; '生日' = 'birthday'
    '节日' = 'holiday'; '春节' = 'Spring Festival'; '中秋节' = 'Mid-Autumn Festival'
    '天气' = 'weather'; '温度' = 'temperature'; '空气' = 'air'; '阳光' = 'sunlight'
    '月亮' = 'moon'; '星星' = 'star'; '天空' = 'sky'; '海洋' = 'ocean'
    '河流' = 'river'; '山脉' = 'mountain'; '森林' = 'forest'; '草地' = 'grassland'
    '动物' = 'animal'; '植物' = 'plant'; '花朵' = 'flower'; '树木' = 'tree'
    '颜色' = 'color'; '红色' = 'red'; '蓝色' = 'blue'; '绿色' = 'green'
    '黄色' = 'yellow'; '黑色' = 'black'; '白色' = 'white'; '灰色' = 'gray'
    '家庭' = 'family'; '父亲' = 'father'; '母亲' = 'mother'; '孩子' = 'child'
    '丈夫' = 'husband'; '妻子' = 'wife'; '兄弟' = 'brother'; '姐妹' = 'sister'
    '爷爷' = 'grandfather'; '奶奶' = 'grandmother'; '邻居' = 'neighbor'; '客人' = 'guest'
    '职业' = 'occupation'; '工程师' = 'engineer'; '设计师' = 'designer'; '程序员' = 'programmer'
    '经理' = 'manager'; '老板' = 'boss'; '员工' = 'employee'; '客户' = 'client'
    '产品' = 'product'; '服务' = 'service'; '价格' = 'price'; '费用' = 'cost'
    '工资' = 'salary'; '收入' = 'income'; '支出' = 'expense'; '预算' = 'budget'
    '合同' = 'contract'; '协议' = 'agreement'; '法律' = 'law'; '规则' = 'rule'
    '政策' = 'policy'; '市场' = 'market'; '经济' = 'economy'; '金融' = 'finance'
    '投资' = 'investment'; '利润' = 'profit'; '风险' = 'risk'; '机会' = 'opportunity'
    '挑战' = 'challenge'; '目标' = 'goal'; '计划' = 'plan'; '项目' = 'project'
    '会议' = 'meeting'; '任务' = 'task'; '进度' = 'progress'; '报告' = 'report'
    '文档' = 'document'; '资料' = 'material'; '信息' = 'information'; '消息' = 'message'
    '邮件' = 'email'; '电话' = 'phone'; '地址' = 'address'; '地图' = 'map'
    '导航' = 'navigation'; '位置' = 'location'; '方向' = 'direction'; '距离' = 'distance'
    '时间' = 'time'; '日期' = 'date'; '星期' = 'week'; '月份' = 'month'
    '年份' = 'year'; '小时' = 'hour'; '分钟' = 'minute'; '秒钟' = 'second'
    '早上' = 'morning'; '上午' = 'morning'; '中午' = 'noon'; '下午' = 'afternoon'
    '晚上' = 'evening'; '今天' = 'today'; '明天' = 'tomorrow'; '昨天' = 'yesterday'
    '现在' = 'now'; '最近' = 'recently'; '以前' = 'before'; '以后' = 'later'
    '开始' = 'start'; '结束' = 'end'; '继续' = 'continue'; '暂停' = 'pause'
    '打开' = 'open'; '关闭' = 'close'; '保存' = 'save'; '删除' = 'delete'
    '搜索' = 'search'; '选择' = 'choose'; '输入' = 'input'; '输出' = 'output'
    '显示' = 'display'; '更新' = 'update'; '安装' = 'install'; '部署' = 'deploy'
    '测试' = 'test'; '检查' = 'check'; '验证' = 'verify'; '分析' = 'analyze'
    '设计' = 'design'; '开发' = 'develop'; '实现' = 'implement'; '支持' = 'support'; '随便' = 'casual'; '随意' = 'casual'; '手段' = 'method'
    '时期' = 'period'; '阶段' = 'stage'; '方式' = 'way'; '办法' = 'way'
    '水平' = 'level'; '状态' = 'state'; '情况' = 'situation'; '环境' = 'environment'
    '研究' = 'research'
    '删掉' = 'delete'
    '年代' = 'era'
    '过程' = 'process'
    '方法' = 'method'
    '目的' = 'purpose'
    '影响' = 'impact'
    '数量' = 'quantity'
    '条件' = 'condition'
    '关系' = 'relationship'
    '发展' = 'development'
    '减少' = 'reduce'
    '使用' = 'use'
    '提供' = 'provide'
    '保持' = 'keep'
    '参加' = 'join'
    '控制' = 'control'
    '记录' = 'record'
    '调查' = 'investigate'
    '回答' = 'answer'
    '描述' = 'describe'
    '相信' = 'believe'
    '害怕' = 'fear'
    '想要' = 'want'
    '应该' = 'should'
    '已经' = 'already'
    '经常' = 'often'
    '非常' = 'very'
    '稍微' = 'slightly'
    '大概' = 'probably'
    '其实' = 'actually'
    '首先' = 'first'
    '例如' = 'for example'
    '关于' = 'about'
    '因为' = 'because'
    '虽然' = 'although'
    '或者' = 'or'
    '东西' = 'thing'
    '内容' = 'content'
    '图片' = 'picture'
    '宽度' = 'width'
    '整体' = 'whole'
    '很少' = 'few'
    '自己' = 'self'
    '家人' = 'family'
    '学生' = 'student'
    '公司' = 'company'
    '医院' = 'hospital'
    '餐厅' = 'restaurant'
    '火车' = 'train'
    '手机' = 'phone'
    '软件' = 'software'
    '系统' = 'system'
    '界面' = 'interface'
    '设置' = 'settings'
    '运行' = 'run'
    '查找' = 'find'
    '升级' = 'upgrade'
    '稳定' = 'stable'
    '简单' = 'simple'
    '重要' = 'important'
    '明显' = 'obvious'
    '错误' = 'error'
    # Core conversational words: concise, natural equivalents. These
    # intentionally override poor first senses imported from a dictionary.
    '的' = 'of'
    '他' = 'he'
    '在' = 'at'
    '和' = 'and'
    '要' = 'want'
    '不能' = "can't"
    '说' = 'say'
    '去' = 'go'
    '买' = 'buy'
    '喜欢' = 'like'
    '等一等' = 'hold on'
    '请稍等' = 'please wait a moment'
    '这个' = 'this'
    '谁' = 'who'
    '哪个' = 'which'
    '我们' = 'we'
    '时候' = 'time'
    '问题' = 'question'
    '然后' = 'then'
    '一下' = 'a bit'
    '还没有' = 'not yet'
    '没问题' = 'no problem'
    '谢谢你' = 'thank you'
    '回头见' = 'see you later'
    '一路顺风' = 'have a safe trip'
    '说得对' = 'good point'
    '我不同意' = "I don't agree"; '我吃素' = "I'm vegetarian"; '不要辣' = 'no spicy food'
    '买单' = 'the bill, please'
    '可以用英语说吗' = 'could you say that in English?'
    '怎么写' = 'how do you write it?'
    '多少钱一个' = 'how much each?'
    '请给我' = 'please give me'
    '辛苦了' = 'thanks for your hard work'
    '一般般' = 'so-so'
    '我也一样' = 'same here'
    '洗手间在哪里' = 'where is the restroom?'
    '太卡了' = "it's lagging"
    '网络' = 'network'
    '文件夹' = 'folder'
    '接口' = 'interface'
    '输入法' = 'input method'
    '按钮' = 'button'
    '失败' = 'fail'
    '工作' = 'work'
    '火车站' = 'train station'
    '超市' = 'supermarket'
    '茶' = 'tea'
    '雨' = 'rain'
    '好吃' = 'delicious'
    '开心' = 'happy'
    '困' = 'sleepy'
    '贵' = 'expensive'
    '少' = 'few'
    '新' = 'new'
    '真' = 'real'
    '远' = 'far'
    '對方' = 'place'
    '對付' = 'handle'
    '对方' = 'the other person'
    '摩托車' = 'motorcycle'
    '有限責任公司' = 'limited liability company'
    '人民代表大會' = "National People's Congress"; '人民代表大会' = "National People's Congress"
    '中級人民法院' = "intermediate people's court"; '中级人民法院' = "intermediate people's court"
    '有關部門' = 'the relevant authorities'
    '保險公司' = 'insurance company'
    '计算机视觉' = 'computer vision'
    '分布式系统' = 'distributed system'
    '临床诊断' = 'clinical diagnosis'
    '资产负债' = 'assets and liabilities'
    '软件测试' = 'software testing'
    '数据科学' = 'data science'
    # High-frequency two-character words observed as the first real Rime
    # candidate in the coverage probe. Keep these as conversational glosses,
    # not dictionary definitions.
    '监督' = 'supervise'
    '只为' = 'only for'
    '院长' = 'director'
    '不与' = 'do not with'
    '用车' = 'use a car'
    '调整' = 'adjust'
    '实时' = 'real-time'
    '版权' = 'copyright'
    '改革' = 'reform'
    '守法' = 'law-abiding'
    '非法' = 'illegal'
    '违法' = 'illegal'
    '债券' = 'bond'
    '苹果' = 'apple'
    '招标' = 'tender'
    '评论' = 'comment'
    '冷静' = 'calm'
    '机构' = 'organization'
    '分享' = 'share'
    '债务' = 'debt'
    '极其' = 'extremely'
    '提升' = 'improve'
    '查处' = 'investigate'
    '缺陷' = 'defect'
    '戒指' = 'ring'
    '需求' = 'need'
    '积分' = 'points'
    # Short conversational sentences whose first candidate is otherwise a
    # fragment or a homophone in the stock Rime dictionary.
}

$entries = @{}
if (Test-Path -LiteralPath $OutputPath -PathType Leaf) {
    foreach ($line in [IO.File]::ReadLines($OutputPath, [Text.Encoding]::UTF8)) {
        $tab = $line.IndexOf("`t")
        if ($tab -gt 0) {
            $entries[$line.Substring(0, $tab)] = $line.Substring($tab + 1)
        }
    }
}
foreach ($key in $overrides.Keys) {
    $entries[$key] = $overrides[$key]
}

$heads = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($name in @('base.dict.yaml', 'ext.dict.yaml', 'tencent.dict.yaml', 'others.dict.yaml', '8105.dict.yaml')) {
    $path = Join-Path $RimeDictionaryDirectory $name
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { continue }
    foreach ($line in [IO.File]::ReadLines($path, [Text.Encoding]::UTF8)) {
        if ($line.Length -eq 0 -or $line[0] -eq '#') { continue }
        $tab = $line.IndexOf("`t")
        if ($tab -lt 1) { continue }
        $word = $line.Substring(0, $tab)
        if ($word.Length -lt 1 -or $word.Length -gt 12) { continue }
        $ok = $true
        foreach ($ch in $word.ToCharArray()) {
            if ($ch -lt 0x3400 -or $ch -gt 0x9fff) { $ok = $false; break }
        }
        if ($ok) { [void]$heads.Add($word) }
    }
}

function Get-ShortGloss([string]$raw) {
    # A spoken translation should be the first useful sense, never a
    # dictionary explanation. Prefer entries without semicolons; fall back
    # to the first semicolon-delimited sense only when it is short.
    $variants = @($raw -split '/')
    foreach ($variant in $variants) {
        $sense = $variant.Trim()
        if (-not $sense) { continue }
        $sense = $sense -replace '^\([^)]*\)\s*', ''
        $sense = $sense -replace '\s*\([^)]*\)', ''
        $sense = $sense -replace '^(?:to|a|an|the)\s+', ''
        $sense = $sense -replace '\s+', ' '
        if ($sense -match 'CL:|used in|variant of|surname|\[|\]|\(|\)|;|/') { continue }
        if ($sense -notmatch '[A-Za-z]') { continue }
        if ($sense.Length -lt 1 -or $sense.Length -gt 24) { continue }
        return $sense.Trim()
    }
    $first = (($raw -split '/')[0].Trim())
    if (-not $first) { return $null }
    $first = $first -replace '^\([^)]*\)\s*', ''
    $first = $first -replace '\s*\([^)]*\)', ''
    $first = ($first -split ';', 2)[0].Trim()
    $first = $first -replace '^(?:to|a|an|the)\s+', ''
    $first = $first -replace '\s+', ' '
    if ($first.Length -lt 1 -or $first.Length -gt 24) { return $null }
    if ($first -match 'CL:|used in|variant of|surname|\[|\]|\(|\)|;|/') { return $null }
    if ($first -notmatch '[A-Za-z]') { return $null }
    return $first.Trim()
}

function Test-ProperNounGloss([string]$gloss) {
    # CC-CEDICT sometimes lists a magazine/place/person before the common
    # sense. Do not let a capitalized proper noun win when a normal sense
    # exists; common words are expected to produce a lower-case gloss.
    return $gloss -cmatch '^[A-Z][A-Za-z]' -and
        $gloss -notmatch '^(?:I|I''m|I''ve|I''ll|I''d)$'
}
$gzip = [IO.Compression.GZipStream]::new(
    [IO.File]::OpenRead($CedictArchive),
    [IO.Compression.CompressionMode]::Decompress)
$reader = [IO.StreamReader]::new($gzip, [Text.Encoding]::UTF8)
try {
    while ($null -ne ($line = $reader.ReadLine())) {
        if ($line.StartsWith('#')) { continue }
        $match = [regex]::Match($line, '^(\S+) (\S+) \[[^\]]+\] /(.*)/$')
        if (-not $match.Success) { continue }
        $traditional = $match.Groups[1].Value
        $simplified = $match.Groups[2].Value
        $keys = @($simplified)
        if ($traditional -ne $simplified) { $keys += $traditional }
        foreach ($key in $keys) {
            if ($key.Length -lt 1 -or $key.Length -gt 12) { continue }
            if (-not $heads.Contains($key) -or $overrides.ContainsKey($key)) { continue }
            $gloss = Get-ShortGloss $match.Groups[3].Value
            if (-not $gloss) { continue }
            if (-not $entries.ContainsKey($key)) {
                $entries[$key] = $gloss
            } else {
                $current = [string]$entries[$key]
                $currentProper = Test-ProperNounGloss $current
                $candidateProper = Test-ProperNounGloss $gloss
                if ($currentProper -and -not $candidateProper) {
                    $entries[$key] = $gloss
                } elseif ($current -match '^(?:to |the |a |an |in |of |for |used |variant |surname )') {
                    $entries[$key] = $gloss
                } elseif (-not $currentProper -and -not $candidateProper -and
                    $gloss.Length -lt $current.Length -and $gloss -notmatch '\s') {
                    $entries[$key] = $gloss
                }
            }
        }
    }
} finally {
    $reader.Dispose()
    $gzip.Dispose()
}

$lines = [Collections.Generic.List[string]]::new()
foreach ($key in ($entries.Keys | Sort-Object)) {
    $value = $entries[$key]
    if ($value.Length -le 24 -and $value -notmatch 'CL:|used in|variant of|surname|\[|\]|\(|\)|;|/|,' ) {
        $lines.Add("$key`t$value")
    }
}
[IO.File]::WriteAllLines($OutputPath, $lines, [Text.UTF8Encoding]::new($false))
Write-Host "entries=$($lines.Count) bytes=$((Get-Item -LiteralPath $OutputPath).Length)"
