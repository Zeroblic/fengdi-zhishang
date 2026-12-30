from inspect_sfx import *
import json,wave,base64,hashlib,shutil,html,re
out=P('战斗与威胁音效草案_V0.3');deliver=P('../outputs')
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def put(p,s):p.write_text(s,encoding='utf8')
def load(fn):
 with wave.open(str(fn),'rb') as w:
  assert w.getparams()[:3]==(1,2,44100)
  return np.frombuffer(w.readframes(w.getnframes()),'<i2')
details,index=json.loads(P('data.json').read_text(encoding='utf8'))
base=P('E:/Code/封地之上');sfx=base/'Fief/Assets/Resources/Audio/SFX'
old=np.zeros(round(4.73*44100))
for t,n in [(0,'urgent'),(1,'urgent'),(2.5,'urgent'),(4,'staff_plus')]:
 x=read(sfx/(n+'.wav'));j=int(t*44100);old[j:j+len(x)]=x
with wave.open('old.wav','wb') as w:
 w.setparams((1,2,44100,0,'NONE',''));w.writeframes(np.round(old*32767).astype('<i2').tobytes())
clips={}
def clip(n,title,p):
 clips[n]=[title,base64.b64encode(p.read_bytes()).decode()]
for n,t in [('guard','新方案 · 盾挡'),('hit','新方案 · 未防守'),('old','现有音效对照')]:clip(n,t,P(n+'.wav'))
rows=ref=table=sources=''
for i,(n,title,ids,when,duration,statsline) in enumerate(details):
 if i in [0,2,4,9]:
  number,group={0:('01','出征号角'),2:('02','东岸威胁'),4:('03','齐射与反击'),9:('04','战斗结算')}[i]
  rows+=f'<h2><small>{number}</small>{group}</h2>'
 p=out/'WAV'/(n+'.wav')
 clip(n,title,p);x=load(p)
 heights=[max(1,int(float(np.max(np.abs(seg)))*15/np.max(np.abs(x)))) for seg in np.array_split(x,64)]
 bars=''.join(f'M{2*j} {16-h}v{2*h}' for j,h in enumerate(heights))
 rows+=f'<article><button data-id="{n}" aria-label="试听{title}">▶</button><div><strong>{title}</strong><p>{when}</p></div><div class="plot"><svg class="wave" viewBox="0 0 128 32" aria-hidden="true"><path d="{bars}" stroke="currentColor" stroke-width="1.4"/></svg><time>{duration:.2f} s</time></div><a class="dl" data-id="{n}" download="{n}.wav" aria-label="下载{title}">↓ WAV</a></article>'
 table+=f'| [{title}](WAV/{n}.wav) | {duration:.2f} | {" + ".join(ids)} | {when} |\n'
for k,(file,a,title,url,link,digest) in index.items():
 ref+=f'<li>{k} · <a target="_blank" rel="noopener" href="{url}">{html.escape(title)}</a> — {html.escape(a)}</li>'
 sources+=f'- **{k}** · {a} — [{title}]({url}) · [取样文件]({link}) · 本地 `Sources/{file}`\n'
page=P('page.tpl').read_text(encoding='utf8').replace('@ROWS@',rows).replace('@REF@',ref).replace('@DATA@',json.dumps(clips,ensure_ascii=False))
name='东岸战报_离线试听.html'
put(out/name,page)
shutil.copy2(out/name,deliver/name)
shutil.copy2(deliver/'战斗与威胁_试听.mp3',out)
put(out/'README.md',f'''# 封地之上 · 战斗与威胁音效选材草案 V0.3
2026-12-29 ｜ 河湾庄园 · 首战演练版 ｜ 待主策划试听，未接入 Unity

[打开离线试听](东岸战报_离线试听.html) · [约 19 秒串听](战斗与威胁_试听.mp3) · [12 个 WAV](WAV/) · [取样文件](Sources/)

**先听「新方案 · 盾挡」，再听现有对照。** 建议优先选短战号、警鼓、张弓。首战只给玩家 4 秒：能否在不看倒计时的情况下，听到拉弦就想起切防守？长号保留给不赶时间的场合，避免跟第一声警鼓争位置。试听串从 0 秒起是短战号与第一轮盾挡，5.48 秒长号，8.95 秒远号，12.10 秒劫粮，14.80 秒起依次为胜、撤、败。

## 对照依据
工程资源目录有 16 个 WAV，Riverbend.Audio.cs 显式加载 15 个。Riverbend.Battle.cs 的开始交锋与两次倒计时均复用急报 urgent；齐射后复用增派 staff_plus；结束时胜利复用岁末，其他结果复用减派。试听页原版对照用工程现有的两个音效按时点重排，不是实机录音，不含点击或配乐。制作这一批是为了让玩家区分事件，不是给每半秒的伤害都加声音。

Skirmish.cs 每 0.5 秒一步，第一轮第 8 步齐射，之后 2 秒可抓破绽。建议开战只在 StartBattle 成功后触发，演练、重温不鸣号。若当步已经分出胜负，只播结算。破绽的 0.24 秒错位仅为试听建议，**不推迟游戏判定**。四月劫粮和三月首次发现要分开，不让普通月结听起来也像开战。

| 场景 / WAV | 秒 | 素材代号 | 触发建议 |
|---|---:|---|---|
{table}
## 来源和使用条件
以下 10 份音源的作者页或包内许可均标注 [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)，允许商用、修改、再分发，不强制署名。保留作者供追溯。9 份 Freesound 均为作者页公开的 HQ MP3 预览，不是上传的无损原件；木击来自 Kenney Impact Sounds 1.0 的固定版本镜像（核对 Git blob 与项目既有许可）。输出 44.1 kHz、16 bit、单声道 PCM WAV，经裁切、变速降调、滤波、叠层与淡入淡出处理；转成 WAV 不会恢复有损细节。并非历史乐器原声：H 为塑料管拟音，W 为处理过的吹瓶声，K 为厨具相击。
 
{sources}
对照额外使用工程中已有的 Kenney [RPG Audio](https://kenney.nl/assets/rpg-audio) 的 dropLeather 与 [Interface Sounds](https://kenney.nl/assets/interface-sounds) 的 click_003，均 CC0。仅用于比较，不算新增素材。

## 验证与恢复
见 [核验](核验/核验.md)、[取样文件和成品 SHA-256](SHA256.txt)。未修改游戏、配乐或保存数据。若不采用，删除本草案目录即可；另有项目进度的相应选材条目可移除。不必还原游戏构建。
''')
test=out/'核验';test.mkdir(exist_ok=True)
for p in P('核验').glob('*.txt'):shutil.copy2(p,test)
for p in ['build.py','survey.py','inspect_sfx.py','pack.py','page.tpl','fetch.log','audit.txt','data.json']:shutil.copy2(p,test)
put(test/'核验.md','''# 音频核验与差异 · V0.3
- 基线：仅检查工程源码、素材及旧选材记录。试听页对照段由原版 urgent / staff_plus 拼接，其余为候选。文件和触发点见上级 README。未运行改版游戏、未做设备听感验收；主策划试听后再决定是否接入。
- 取样：fetch.log 保存 Freesound 请求、退出码和状态（含首次检索 shield hit 的 429 及后续成功请求，未选的素材不归档）。数字文件名 TXT 为作者页标题、授权和预览地址片段。Kenney 木击另以 curl.exe -fsSL --max-time 18 从 README 的固定镜像下载，Git blob 为 17f4e310d406ebe5a732a2fad72e42465f64b1dc。源文件不改写。
- 处理：在工作副本中 python -X utf8 build.py，ffmpeg -v error -y -i preview.wav -b:a 192k ../outputs/战斗与威胁_试听.mp3，python -X utf8 pack.py。脚本作配方存档，依赖工作区检索页和原工程路径，不是安装器。data.json 按素材代号保存原始哈希。audit.txt 为采样分析原始输出，peak 和 rms 单位 dBFS，maxHz 为能量最强的频率，不等于基频。两段 combo 分别为盾挡与未防守。
- 试听建议：先用小音箱检查警鼓是否清楚，再在有配乐时试切防守、收听破绽提示，特别注意抢拍和掩蔽。暂不以数值分析替代实际听感。
''')
put(test/'基线SHA256.txt',''.join(sha(p)+'  '+str(p.relative_to(base))+'\n' for p in [*sorted(sfx.glob('*.wav')),*(base/'Fief/Assets/Scripts'/n for n in ['Riverbend.Battle.cs','Riverbend.Audio.cs','Riverbend.Events.cs','Domain/Skirmish.cs'])]))
put(out/'SHA256.txt',''.join(sha(p)+'  '+p.relative_to(out).as_posix()+'\n' for p in sorted(out.rglob('*')) if p.is_file() and p.name!='SHA256.txt'))
put(P('player.js'),page.split('<script>')[1].split('</script>')[0])
print(shutil.make_archive(str(deliver/out.name),'zip',root_dir='.',base_dir=out.name))

