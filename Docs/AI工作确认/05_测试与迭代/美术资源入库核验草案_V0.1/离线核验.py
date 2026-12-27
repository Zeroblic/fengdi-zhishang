"""Offline candidate-library audit. Run from any directory; never writes to assets."""
from pathlib import Path
import hashlib, json, re, struct, sys
import xml.etree.ElementTree as ET
from html.parser import HTMLParser
from collections import Counter
from PIL import Image
from fontTools.ttLib import TTFont

if not __debug__:
    raise SystemExit("Run without python -O")
sys.stdout.reconfigure(encoding="utf-8")
root=Path(__file__).resolve().parents[2]
art=root/"03_美术与界面"/"商用美术资源草案_V0.1"
j=json.loads((art/"素材台账.json").read_bytes())
def load(f):
    p=(art/f).resolve()
    assert art in p.parents, f
    return p.read_bytes()
def sha(b):return hashlib.sha256(b).hexdigest()
c=Counter()
a={r["id"]:r for r in j["assets"]}
assert len(j["assets"])==len(a)==j["count"]==124
manifest={f["path"]:f for r in a.values() for f in r["files"]}
subdirs=["Textures","Fonts","Models","Reference","Icons"]
real={p.relative_to(art).as_posix() for sub in subdirs for p in (art/sub).rglob("*") if p.is_file()}
assert real==set(manifest) and len(real)==j["fileCount"]==208
for key,v in j["licenses"].items():
    b=load(v["local"])
    assert sha(b)==v["sha256"],key
print("license files",len(j["licenses"]))
notice=load("第三方声明_候选库.txt").decode()
for key in ["MIT","OFL-Sans","OFL-Serif"]:
    assert load(j["licenses"][key]["local"]).decode().replace("\r\n","\n").strip() in notice
for k,v in manifest.items():
    b=load(k)
    assert len(b)==v["bytes"] and sha(b)==v["sha256"],k
    c["bytes"]+=len(b)
    if "upstreamMD5" in v:
        assert hashlib.md5(b).hexdigest()==v["upstreamMD5"],k
        c["source_md5"]+=1
    if k.endswith(".svg"):
        assert not re.search(br"(?i)<!|<script|javascript:|href=|url\(|\son[a-z]+=|<foreignObject",b)
        el=ET.fromstring(b)
        assert el.tag.endswith("}svg") and all(x.tag.split('}')[-1] in ['svg','path','circle','g','line','rect','polyline','polygon','ellipse'] for x in el.iter())
        c["svg"]+=1
    elif k.endswith(".jpg"):
        with Image.open(art/k) as im:
            assert im.format=="JPEG" and list(im.size)==v["pixels"]
            im.load()
        c["jpg"]+=1
assert c["bytes"]==j["bytes"]
print("assets",len(a),"files",len(real),dict(c))
test_chars=set("封地之上粮食 −8金币 −2科技点人口威望兵力帐篷岗位锁定撤下闲置佣兵爵位调岗预计月产住房领地规模0123456789＋−×÷≈%％（）· /")
session_docs=[p for sub in ("01_策划文档","02_数值与配置","03_美术与界面") for p in (root/sub).glob("*.md")]
chars=set(k for p in session_docs+[root/"AGENTS.md",root/"项目进度.md"] for k in p.read_text("utf8") if "\u4e00"<=k<="\u9fff")
print("text corpus",len(session_docs)+2,"unique Han",len(chars))
for r in a.values():
    k=r["files"][0]["path"]
    if r["kind"]=="F":
        b=load(k)
        assert hashlib.sha1(b"blob "+str(len(b)).encode()+bytes([0])+b).hexdigest()==r["gitBlob"]
        with TTFont(art/k,checkChecksums=2) as font:
            cmap=font.getBestCmap()
            missing=sorted(x for x in chars|test_chars if ord(x) not in cmap or cmap[ord(x)]==".notdef")
            assert font['name'].getDebugName(0) in notice
            print(r["id"],r["version"],"missing",missing)
            assert not missing
    if r["kind"]=="G":
        assert r['author'] in ['Lorc','Delapouite'] and r["title"]+' — '+r["author"]+' — '+r["source"] in notice
    if r["kind"]=="R":
        b=load(r["record"])
        assert sha(b)==r["evidence"]["sha256"]
        d=json.loads(b)["data"];web=d["images"]["web"]
        assert d["share_license_status"]=="CC0" and d["accession_number"]==r["slug"]
        assert web["url"]==r["files"][0]["url"] and r["files"][0]["pixels"]==[int(web[z])for z in ("width","height")]
        print(r["id"],r["slug"],"CC0 metadata/file bytes",web["filesize"],len(load(k)))
    if r["kind"]=="M":
        g=json.loads(load(k));directory=Path(k).parent
        paths={(directory/x["uri"]).as_posix() for x in g["images"]+g["buffers"]}
        assert paths=={x["path"]for x in r["files"][1:]} and g["asset"]["version"]=="2.0"
        bins=[load(directory/v["uri"]) for v in g["buffers"]]
        for i,v in enumerate(g["buffers"]):assert len(bins[i])==v["byteLength"]
        for v in g["bufferViews"]:assert v.get("byteOffset",0)+v["byteLength"]<=len(bins[v["buffer"]])
        tri=0
        for mesh in g["meshes"]:
            for p in mesh["primitives"]:
                assert p.get("mode",4)==4
                acc=g["accessors"][p["indices"]];v=g["bufferViews"][acc["bufferView"]]
                assert acc["count"]%3==0 and "byteStride" not in v
                fmt="<"+str(acc["count"])+{5121:"B",5123:"H",5125:"I"}[acc["componentType"]]
                assert acc.get("byteOffset",0)+struct.calcsize(fmt)<=v["byteLength"]
                indices=struct.unpack_from(fmt,bins[v["buffer"]],v.get("byteOffset",0)+acc.get("byteOffset",0))
                assert max(indices)<g["accessors"][p["attributes"]["POSITION"]]["count"]
                tri+=acc["count"]//3
        assert tri==r["triangles"]
        print(r["id"],"dependencies",len(paths),"triangles",tri)
class Page(HTMLParser):
    def __init__(self):
        super().__init__();self.ids=set();self.refs=[];self.ext=0
    def handle_starttag(self,tag,attrs):
        d=dict(attrs)
        assert tag not in {"script","iframe","object","embed","base","form"}
        if "id" in d:
            assert d["id"] not in self.ids,d["id"]
            self.ids.add(d["id"])
        for attr in ["href","src"]:
            if attr in d:
                v=d[attr]
                if v.startswith("https://"):
                    assert tag=="a"; self.ext+=1
                else:self.refs.append(v)
doc=load("选材册.html").decode("utf-8")
pg=Page();pg.feed(doc);pg.close()
pg.refs.extend(re.findall(r"url\('([^']+)'\)",doc))
for v in pg.refs:
    if v.startswith("#"):assert v[1:] in pg.ids,v
    else:assert len(load(v)),v
assert set(a).issubset(pg.ids)
print("HTML local refs including anchors",len(pg.refs),"external links (not fetched)",pg.ext)
s=(root/"03_美术与界面"/"封地之上_界面与交互设计草案_V0.1.md").read_text("utf8")
sec=s[s.index("### 4.17"):s.index("\n## 2.")]
ids="①②③④⑤⑥⑦⑧⑨"; adj={}
for row in sec.splitlines():
    if row.startswith("| 初始庄园") or row.startswith(tuple("| "+i for i in ids)):
        v,k=row.strip("| ").split(" | ")
        adj[0 if v.startswith("初始") else ids.index(v[0])+1]={ids.index(ch)+1 for ch in k if ch in ids}|({0} if "初始庄园" in k else set())
assert len(adj)==10 and all(n in adj[z] for n,g in adj.items() for z in g)
counts=Counter();steps=0
for mask in range(512):
    owned={0}|{i+1 for i in range(9) if mask & (1<<i)}
    seen={0}
    while True:
        more=seen|(set().union(*(adj[n] for n in seen))&owned)
        if more==seen:break
        seen=more
    if owned==seen:
        counts[len(owned)-1]+=1
        steps+=len(set().union(*(adj[n] for n in owned))-owned)
print("local map: edges",sum(map(len,adj.values()))//2,"connected sets",sum(counts.values()),[counts[i] for i in range(10)],"single-area additions",steps)
assert sum(counts.values())==186 and steps==595
print("PASS: offline files, metadata and combinatorics only.")

