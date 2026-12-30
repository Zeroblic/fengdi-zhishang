from inspect_sfx import *
import wave,hashlib,json,shutil,re,html
from survey import listing
S=44100
base=P('E:/Code/封地之上')
out=P('战斗与威胁音效草案_V0.3')
lib=out/'WAV';lib.mkdir(exist_ok=True,parents=True)
src=out/'Sources';src.mkdir(exist_ok=True)
test=P('核验');test.mkdir(exist_ok=True)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
d=listing()
raw={}; index={}; details=[]
for k,n in [('H','539956'),('F','512490'),('W','886007'),('D','345635'),('B','490556'),('A','474121'),('S','370203'),('M','588277'),('K','326868'),('T','impactWood_heavy_002')]:
 p=P(n+('.mp3' if n.isdigit() else '.ogg'))
 if n.isdigit():
  page=P(n+'.html').read_text(encoding='utf8')
  url,title=d[n];author=url.split('/')[4]
  assert 'data-sound-id="'+n+'"' in page and 'href="http://creativecommons.org/publicdomain/zero/1.0/"' in page
  link=re.search('data-static-file-url="(.*?)"',page)[1]
  assert '/'+n+'_' in link
  excerpt='\n'.join(l.strip() for l in page.splitlines() if '<title>' in l or 'Go to the full license text' in l or 'data-static-file-url=' in l)
  (test/(n+'.txt')).write_text(url+'\n'+excerpt+'\n',encoding='utf8')
 else:
  url='https://kenney.nl/assets/impact-sounds';author='Kenney';title=p.name
  link='https://raw.githubusercontent.com/GeorgeQLe/assets-sfx-combat/9662dc1bed3b06ae753045915f9accfac044c7ce/assets/kenney/impact-sounds/Audio/'+p.name
  assert hashlib.sha1(b'blob '+str(p.stat().st_size).encode()+b'\x00'+p.read_bytes()).hexdigest()=='17f4e310d406ebe5a732a2fad72e42465f64b1dc'
  shutil.copy2(base/'Docs/AI工作确认/03_美术与界面/音频选材草案_V0.1/Licenses/Kenney_impact-sounds.txt',src)
 index[k]=[p.name,author,title,url,link,sha(p)]
 shutil.copyfile(p,src/p.name)
 raw[k]=read(p).astype(float)
def sample(n):return round(n*S)
def norm(x,b):return x*(10**(b/20)/np.max(abs(x)))
def edge(x,i=.005,o=.04):
 x=x.copy()
 for a,l in [(x,i),(x[::-1],o)]:
  m=min(len(x),sample(l));a[:m]*=np.sin(np.linspace(0,np.pi/2,m))**2
 return x
def part(k,t,rate,dur,gain,delay=0,fade=.06,attack=.006,lp=5800,hp=36):
 z=raw[k];a=np.arange(sample(dur))*rate+sample(t)
 x=np.interp(a,np.arange(len(z)),z,right=0)
 f=np.fft.rfftfreq(len(x),1/S)
 x=np.fft.irfft(np.fft.rfft(x)/(1+(f/lp)**6)/(1+(hp/(f+1e-6))**6),len(x))
 return np.pad(norm(edge(x,attack,fade),gain),(sample(delay),0))
def mix(*layers):
 y=np.zeros(max(map(len,layers)))
 for x in layers:y[:len(x)]+=x
 return y
def save(fn,x):
 with wave.open(str(fn),'wb') as w:
  w.setparams((1,2,S,0,'NONE',''));w.writeframes(np.round(x*32767).astype('<i2').tobytes())
sounds={}
def add(n,title,ids,when,b,*layers):
 x=edge(norm(mix(*layers),b),.005,.024)
 save(lib/(n+'.wav'),x)
 sounds[n]=x
 details.append([n,title,ids,when,round(len(x)/S,3),stats(x)])
 print(n,stats(x))
p=part
def drum(level,at=0,r=1):
 return mix(p('D',0,r,.69,level,at,.18),p('D',0,r*2.04,.41,level-5,at+.005,.13),p('D',0,r*3.96,.23,level-10,at+.011,.09))
def steel(level,at=0,r=.72):return p('M',14.045,r,.43,level,at,.13,lp=5200)
def wood(level,at=0,r=1):return p('T',0,r,.20,level,at,.06)
add('start_horn','开战 · 短战号','HD','实战开始吹一次。0.96 秒收住，给第一次预警留空。',-10,
 p('H',.038,.58,.96,0,0,.33,.04,3200),p('H',.04,.29,.89,-8,.033,.34,.05,1400),drum(-5))
add('start_long','开战 · 山谷长号','HF','备选。适合战前展示，不与短战号连播。',-11,
 p('H',.03,.54,2.76,0,0,.94,.08,2800),p('F',.32,.373,2.92,-6,.07,1.05,.29,1900),p('H',.03,.269,2.42,-7,.08,.9,.14,900))
add('camp_distant','三月 · 林外远号','F','首次发现东岸营地。只传来远号，不敲鼓。',-13,
 p('F',.42,.43,2.66,0,0,1.08,.25,1350),p('F',.43,.215,2.42,-4,.09,1.06,.36,700))
add('raid_alarm','四月 · 劫粮警报','WDT','首次实际劫粮。两记闷鼓压着低号，重开面板不重复。',-9,
 p('W',.85,.31,1.86,-4,0,.81,.14,1100),drum(0),wood(-6,.01),drum(-2,.37,.9))
add('warn_drum','齐射前 3 秒 · 警鼓','DT','一次重拍。对应现有 VolleyIn == 6。',-8,
 drum(0,0,1.17),wood(-3,.012,1.46))
add('warn_bow','齐射前 1.5 秒 · 张弓','BD','先轻击，再拉弦。听到这一声就该切防守。',-9,
 p('B',.12,.84,.86,0,0,.18,.03,5700,115),drum(-2,0,1.43),p('B',.12,.69,.8,-6,.072,.16,.05,4200,120))
add('volley_guard','齐射 · 盾挡','ASMT','防守接住齐射。短促金属碰撞后迅速收声。',-8,
 p('S',0,.94,.53,0,0,.14,lp=2900),wood(-3,.003),steel(-3,.014),p('A',.69,1.03,.37,-6,0,.13))
add('volley_hit','齐射 · 箭入木','ATD','没切防守。散落的箭声和更长的低频，与盾挡二选一。',-8,
 p('A',.69,.81,.84,-2,0,.19),wood(0,0,1.22),wood(-5,.237,1.57),drum(-2,.021,.99))
add('opening','破绽 · 拔锋','KM','两秒反击窗口开始时提示一次。若已有齐射声，延后约 0.24 秒。',-11,
 p('K',.018,.58,.38,0,0,.09,.012,4400),steel(-4,.065,.55))
add('victory','胜利 · 盾阵应和','MDH','胜利结算。两声金属碰击，短号作答，不再借用岁末钟。',-9,
 steel(0),drum(-3),steel(-2,.19,.86),p('H',.043,.79,1.04,-4,.24,.48,.05,3500))
add('withdraw','撤退 · 远号消退','FD','长按撤退成功后再响；中途松开不播。',-11,
 p('F',4.28,.51,1.57,0,0,.55,.07,1600),drum(-1,.01,.94))
add('defeat','败退 · 沉盾落地','STD','失败结算。盾落地后只留一记低鼓，不与撤退号混用。',-9,
 p('S',0,.63,.81,0,0,.23,lp=1300),wood(-2,.07,.86),drum(-2,.29,.9))
def demo(guard):
 return mix(*(np.pad(sounds[n],(sample(t),0)) for t,n in [(0,'start_horn'),(1,'warn_drum'),(2.5,'warn_bow'),(4,'volley_guard' if guard else 'volley_hit'),(4.24,'opening')]))
for g in (True,False):
 y=demo(g)
 print('combo',g,stats(y));assert np.max(abs(y))<.72
 save(P('guard.wav' if g else 'hit.wav'),y)
seq=[('camp_distant',8.95),('raid_alarm',12.1),('start_long',5.48),('victory',14.8),('withdraw',16.5),('defeat',18.46)]
reel=mix(np.pad(demo(True),(sample(.08),0)),*(np.pad(sounds[n],(sample(t),0)) for n,t in seq))
save(P('preview.wav'),norm(reel,-4))
P('data.json').write_text(json.dumps([details,index],ensure_ascii=False,indent=1),encoding='utf8')

