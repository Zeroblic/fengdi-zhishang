"""仅用于比较设计假设，无交互或游戏工程依赖。Python 3.10+"""
import json, random, math
from pathlib import Path
from statistics import median
D=Path(__file__).resolve().parent
P=json.loads((D/'参数草案_V0.1.json').read_text(encoding='utf8'))
B=P['建筑费用_岗位_单产_容量']
W=P['严冬']
R=P['爵位_庄数_威望_月增']
A=P['远征_庄数_敌力_月税']
def fee(n,c):
    a,b=P['军费']
    return round(min(c,n)*a+max(0,n-c)*b,2)
def recover(t,x):
    return 2 if x<0 else max(0,t-1)
def fight(n,enemy,tech,f,g,home):
    b=P['战斗']
    x,y,z=P['短缺减幅']
    hp=n*(1-min(z,x*bool(f)+y*bool(g)))*(1.2 if home and 'M7' in tech else 1)
    rem=hp
    tick=0
    while rem>1e-8 and enemy>1e-8:
        tick+=1
        guard=tick%10==2
        rem-=b['齐射']*b['减伤后倍率']*(.9 if 'M2' in tech else 1) if guard else b['普攻']
        enemy-=b['防守'] if guard else b['进攻']*(1.1 if 'M5' in tech else 1)
    win=enemy<=1e-8 and (home or rem>1e-8)
    loss=math.floor(n*(1-max(0,rem)/hp if hp else 0)*b['伤亡']*(.8 if 'M8' in tech else 1)+.500000001)
    return win,n-loss

def run(seed,expand,winter,policy='候选',trace=None,fort=False,no_tax=False,territory=None):
    rng=random.Random(seed)
    delays=random.Random(seed+10000)
    o=P['开局']
    food,gold,n=o['粮'],o['金'],o['兵']
    people=[0]*3

    # 初始居民优先，难民排末尾
    queue=[0]*o['人口'][0]+[1]*o['人口'][1]+[2]+[0]*o['难民']
    homes=[1,1]
    farms=[1]
    market=keep=camp=1
    lab=points=rank=prestige=tax=target=due=0
    lands=start=1
    balance=stage=burst=badf=badg=cuts=0
    high=[0]*4
    tech=[]
    research='E2 E1 E3 M1 M2 M5 M4 M7 E6 E4 E7 M3 E5 M6'.split()
    if (expand or territory) and not fort: research[7]='M8'
    def support():
        return min(lands-1,9)*.5+min(max(0,lands-10),20)+max(0,lands-30)*.2
    def val(k,l,i=3):
        return B[k][l-1][i] if l else 0
    def promote():
        nonlocal rank
        while rank<4 and lands>=R[rank+1][0] and prestige>=R[rank+1][1]:
            rank+=1
    def cap():
        return val('主堡',keep)+val('兵营',camp)+10*('M1' in tech)+(int(territory[0]*support()) if territory else 0)
    def house():
        return sum(val('住宅',l)+('E3' in tech) for l in homes)
    def used():
        return sum(a*b for a,b in zip(people,P['住房']))
    def settle():
        for j in queue[:]:
            if used()+P['住房'][j]<=house():
                people[j]+=1
                queue.remove(j)
    def buy(k,l,extra=0):
        nonlocal gold
        price=val(k,l,0)+extra
        if gold>=price:
            gold=round(gold-price,2)
            actions.append(k+str(l))
            return True
        return False
    def log():
        if trace is not None:
            trace.append(f"|{m}|{stage+1}|{'、'.join(actions) or '—'}|{sum(people)}+{len(queue)}|{food}|{gold:.1f}|{points}|{n}/{cap()}|{lands}/{prestige}|")
    def end(ok):
        log()
        return (ok,m,food,gold,n,lands,badf,badg,cuts,arrival)
    arrival=None; station=merc=expiry=0
    for m in range(1,120):
        actions=[]
        if m==expiry:merc=0
        if m>1 and not g:
            balance+=train*min(1,cap()/max(1,n))
            n+=int(balance)
            balance%=1
        if m==1: f=g=0
        settle()
        if m==burst and stage==2: arrival=(food,gold,n)
        if m==burst and (stage<2 or not winter):
            total=n+merc
            ok,left=fight(total,P['入侵'][stage],tech,f,g,True)
            merc-=int((total-left)*merc/max(1,total)+.5)
            n=left-merc
            actions.append('守胜' if ok else '沦陷')
            if not ok or stage==2:return end(ok)
        cold=stage==2 and winter and burst and m>=burst
        if cold and m==burst+W['期限']:
            ok,n=fight(n,W['溃兵'],tech,f,g,True)
            actions.append('守胜' if ok else '沦陷')
            return end(ok)
        income=tax
        if due==m:
            count,enemy,t=A[target]
            ok,n=fight(n,enemy,tech,f,g,False)
            actions.append('远胜' if ok else '远败')
            if ok:
                lands+=count
                prestige+=count*P['每庄威望']
                if not no_tax: tax+=t
                target+=1
                promote()
            due=0
        if cold and policy!='守庄':
            k='旧' if policy=='旧案' else ''
            if food>=W[k+'粮'] or gold>=W[k+'金']:
                if food>=W[k+'粮']: food-=W[k+'粮']; actions.append('交粮')
                else: gold-=W[k+'金']; actions.append('交金')
                return end(True)
        if (gold>=100 if territory else expand) and stage==2 and burst and m==locked+2 and not winter:
            while station<2 and buy('佣兵站',station+1,P['开垦'] if not station else 0):station+=1
            merc=min(val('佣兵站',station),int(gold/P['佣兵单价']))
            gold=round(gold-merc*P['佣兵单价'],2)
            expiry=m+3
            actions.append('雇'+str(merc))
        if expand and (stage or target==0) and not burst and not due and target<(4 if expand==1 else 8) and rank>=target//2 and n>=A[target][1]*.82 and (stage!=1 or target<2):
            due=m+P['等待']
            actions.append('宣战')
        if len(tech)<len(research):
            key=research[len(tech)]
            if points>=P['科技点'][key]:
                points-=P['科技点'][key]
                tech.append(key)
                actions.append(key)
        if len(farms)==1 and buy('农田',1):farms.append(1)
        if queue and 1 in homes and buy('住宅',2):homes[homes.index(1)]=2
        settle()
        if not lab and buy('天文台',1):lab=1
        elif market==1 and buy('交易所',2):market=2
        elif keep==1 and buy('主堡',2):keep=2
        elif camp==1 and keep>=2 and buy('兵营',2):camp=2
        elif queue and len(homes)<3 and keep>=2 and buy('住宅',1,P['开垦']):homes.append(1)
        elif queue and 2 in homes and 'E6' in tech and keep==3 and buy('住宅',3):homes[homes.index(2)]=3
        elif keep==2 and buy('主堡',3):keep=3
        elif camp==2 and keep==3 and 'M4' in tech and buy('兵营',3):camp=3
        elif food<45 and 1 in farms and buy('农田',2):farms[farms.index(1)]=2
        elif food<65 and 2 in farms and keep==3 and 'E4' in tech and buy('农田',3):farms[farms.index(2)]=3
        elif market==2 and keep==3 and 'E5' in tech and buy('交易所',3):market=3
        settle()
        if people[1]<3 and people[0]>4 and used()+1<=house() and gold>=P['转阶金'][0]:
            people[0]-=1
            people[1]+=1
            gold-=P['转阶金'][0]
            actions.append('转自由民')
        s,u,v=people
        study=min(v,lab)
        avail=u+v-study
        trade=min(avail,val('交易所',market,1))
        staff=min(avail-trade,val('兵营',camp,1))
        train=val('主堡',keep,2)+staff*val('兵营',camp,2)
        if territory: train+=territory[1]*support()
        farmers=s+min(u,avail-trade-staff)
        harvest=worked=0
        for l in sorted(farms,reverse=True):
            j=min(farmers-worked,val('农田',l,1))
            worked+=j
            harvest+=j*max(0,val('农田',l,2)+('E1' in tech)-(W['减产'] if cold else 0))
        idle=sum(people)-study-trade-staff-worked
        assert idle>=0 and used()<=house()
        food+=harvest+idle*P['闲置']-(sum(people)+len(queue))*P['口粮']
        revenue=income+P['庄租']+trade*(val('交易所',market,2)+('E2' in tech))+3*v*('E7' in tech)
        if gold+revenue<fee(n,cap()) and n>cap():
            cuts+=1
            n=cap()
            actions.append('裁超编')
        gold=round(gold+revenue-fee(n,cap()),2)
        points+=study*val('天文台',lab,2)
        old=f
        f,g=recover(f,food),recover(g,gold)
        badf+=food<0
        badg+=gold<0
        if not f and not g:prestige+=R[rank][2];promote()
        high=list(map(max,high,[sum(people),cap(),len(tech),lands]))
        a,b,*req=P['阶段_最早_最迟_人口_容量_科技_庄数'][stage]
        age=m-start+1
        if not burst and (age>=b or age>=a and sum(i>=j for i,j in zip(high,req))>=2):
            locked=m
            burst=m+delays.randint(*P['准备月'])+1
            actions.append('锁定')
        log()
        if m==burst and stage<2:stage+=1;start=m+1;burst=0
        for j,(base,rate) in enumerate(P['增长']):
            r=rng.random()
            if not old and people[j]:
                queue.extend([j]*int(base+rate*people[j]+r))
    raise AssertionError('阶段未结束')

def report():
    assert fee(80,60)==10 and recover(recover(2,0),0)==0
    assert fight(0,10,[],0,0,True)==(False,0)
    lines=['# 离线复算记录 V0.1（草案）','','每组相同的 200 个种子，前两场固定战事。末月为停止月；到场库存只统计进入终局爆发月的样本。负月按余额统计，不含恢复等待月。','','|路线|第三场|到场|首月可付|过关|停止月中位|到场粮/金/兵中位|出现负粮/负金的局数|裁军局数|','|---|---|---:|---:|---:|---:|---|---|---:|']
    for e in [0,1,2]:
        for w,k in [(False,'围城'),(True,'旧案'),(True,'候选'),(True,'守庄')]:
            rows=[run(i,e,w,k) for i in range(200)]
            arr=[r[-1] for r in rows if r[-1]]
            print(e,k,len(arr),sum(x[0] for x in rows))
            prefix='旧' if k=='旧案' else ''
            pay=sum(x>=W[prefix+'粮'] or y>=W[prefix+'金'] for x,y,_ in arr) if k in ('候选','旧案') else '—'
            stats='/'.join(f'{median(t):g}' for t in zip(*arr))
            lines.append(f"|{['留守','稳扩','抢地'][e]}|{k}|{len(arr)}|{pay}|{sum(r[0] for r in rows)}|{median(r[1] for r in rows):g}|{stats}|{sum(r[6]>0 for r in rows)}/{sum(r[7]>0 for r in rows)}|{sum(r[8]>0 for r in rows)}|")

    lines+=['','## 围城单因素对照','','只改一项后重跑；到场金为到达者中位数，建设和后续行为会随余额变化。','','|路线|改动|到场|过关|到场金|','|---|---|---:|---:|---:|']
    for e in [1,2]:
        for label in ['原样','改学本土设防','取消附庸税']:
            rows=[run(i,e,False,fort=label=='改学本土设防',no_tax=label=='取消附庸税') for i in range(200)]
            money=[r[-1][1] for r in rows if r[-1]]
            lines.append(f"|{['','稳扩','抢地'][e]}|{label}|{len(money)}|{sum(r[0] for r in rows)}|{median(money) if money else 0:.1f}|")
    lines+=['','## 平地守庄最低实兵（无战斗科技、无佣兵、只在齐射防守）','']
    for f,g in [(0,0),(1,0),(0,1),(1,1)]:
        need=next(n for n in range(1,10000) if fight(n,W['溃兵'],[],f,g,True)[0])
        lines.append(f"- 缺粮 {f}、缺金 {g}：{need} 人")
    for e in [0,1,2]:
        lines+=['','## '+(['留守','稳扩','抢地'][e])+' · 种子 0 · 候选严冬','','通常列月末、增长前；终止行列停止瞬间。人口为入住+帐篷；建设数字为目标等级。','','|月|阶段|操作/事件|人口|粮|金|点|实兵/容|庄/望|','|---:|---:|---|---|---:|---:|---:|---|---|']
        run(0,e,True,trace=lines)
    (D/'离线复算记录草案_V0.1.md').write_text('\n'.join(lines)+'\n',encoding='utf8')
if __name__=='__main__':report()



