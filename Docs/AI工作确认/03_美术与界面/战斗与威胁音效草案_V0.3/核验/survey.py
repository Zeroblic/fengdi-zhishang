import sys,re,subprocess,pathlib,json,html,concurrent.futures as cf,urllib.parse as u
P=pathlib.Path
def fetch(a):
 name,url=a
 if not P(name).exists():
  cmd=['curl.exe','--max-time','24','-fsSL','-o',name,'-w','%{http_code}',url]
  r=subprocess.run(cmd,capture_output=True)
  with open('fetch.log','a') as f: print(cmd,r.returncode,r.stdout,r.stderr,file=f)
  if r.returncode:print(name,r.returncode,r.stderr);return
 if name.endswith('.html'):
  s=P(name).read_text(encoding='utf8')
  if name.startswith('q'):
   print(name, ' '.join([p.split('/')[4]+':'+html.unescape(t)[:35] for p,t in re.findall('href="(/people/[^"]+/sounds/\\d+/)" title="([^"]+)"',s)[:10]]))
  else:
   print(name,re.findall('<title>(.*?)</title>',s)[:1],re.findall('(?:https?:)?//creativecommons.org/[^"< ]+',s)[:1],re.findall('data-static-file-url="(.*?)"',s)[:1],re.findall('meta (?:name="description"|property="og:description") content="([^"]*)',s)[:1].__str__()[:360])
def listing():
 d={}
 for fn in [P('fs.html'),*P('.').glob('q*.html')]:
  for p,t in re.findall('href="(/people/[^"]+/sounds/\\d+/)" title="([^"]+)"',fn.read_text(encoding='utf8')):d[p.split('/')[4]]=['https://freesound.org'+p,html.unescape(t)]
 return d
if __name__=='__main__':
 jobs=[]
 for z in sys.argv[1:]:
  if z.startswith('q'):jobs.append((z+'.html','https://freesound.org/search/?q='+z[1:]+'&f=license%3A%22Creative+Commons+0%22'))
  elif z.isdigit():jobs.append((z+'.html',listing()[z][0]))
  elif z.startswith('a'):
   n=z[1:];s=P(n+'.html').read_text(encoding='utf8');assert 'creativecommons.org/publicdomain/zero/' in s
   jobs.append((n+'.mp3',re.search('data-static-file-url="(.*?)"',s)[1]))
 with cf.ThreadPoolExecutor(2) as t:list(t.map(fetch,jobs))

