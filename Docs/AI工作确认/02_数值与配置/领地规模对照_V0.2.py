"""使用未参与初筛的种子，复用 V0.1 的月结。"""
import runpy
from pathlib import Path
from statistics import median
D=Path(__file__).resolve().parent
d=runpy.run_path(str(D/'离线推演_V0.1.py'))
out=['# 领地规模对照记录 V0.2（草案）','','每格 200 次；种子 200–399。庄数为停止时中位数，兵与金为到达终局时中位数，不含佣兵。过关数分母含未到终局的样本。','','|条件|路线|庄数|终局|到场|实兵|金|过关数|','|---|---|---:|---|---:|---:|---:|---:|']
for label,bonus,fort in [('提高压力但不增援',(0,0),True),('规模增援＋设防',(5,.7),True),('规模增援＋救护',(5,.7),False)]:
    d['P']['入侵'][2]=350
    d['W'].update(溃兵=365,粮=540,金=380)
    for e,name in enumerate(['留守','稳扩','抢地']):
        for w in [False,True]:
            rows=[d['run'](i,e,w,fort=fort,territory=bonus) for i in range(200,400)]
            arr=[r[-1] for r in rows if r[-1]]
            out.append(f"|{label}|{name}|{median(r[5] for r in rows):g}|{'严冬' if w else '围城'}|{len(arr)}|{median(a[2] for a in arr):g}|{median(a[1] for a in arr):.1f}|{sum(r[0] for r in rows)}|")
(D/'领地规模对照记录草案_V0.2.md').write_text('\n'.join(out)+'\n',encoding='utf8')
