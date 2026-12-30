<!doctype html>
<html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>封地之上｜东岸战报 · 音效试听</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#0e191c;color:#f7eed9;font:16px/1.65 system-ui,"Microsoft YaHei",sans-serif}main{width:min(960px,92%);margin:auto;padding:42px 0 125px}header{display:flex;align-items:center;gap:22px}h1,h2{font-family:"Songti SC",SimSun,serif;margin:0}h1{font-size:clamp(27px,5vw,44px);letter-spacing:.06em}h2{font-size:24px;margin-top:32px;padding:6px 0 11px;border-bottom:1px solid #78684a}h2 small{font:14px system-ui;color:#dcbb82;padding-right:14px}p{margin:5px 0 12px;color:#b7c6c4}small,.gold,a{color:#ebc98e}small{letter-spacing:.12em;font-size:13px}a{text-underline-offset:4px}button,.dl{font:inherit;font-size:15px;background:#1d3438;color:#f8dfae;border:1px solid #57706d;padding:9px 15px;cursor:pointer;border-radius:5px;text-decoration:none;white-space:nowrap}button:hover,.dl:hover,button.on,button.primary{background:#efce94;color:#142125;border-color:#efce94}button.on{box-shadow:0 0 0 3px #fff9}button:focus-visible,a:focus-visible{outline:3px solid white}section{margin-top:28px;background:linear-gradient(115deg,#20393a,#19272c);padding:22px 25px 26px;border:1px solid #48615d;border-radius:9px}nav{display:flex;flex-wrap:wrap;gap:12px;margin:16px 0 20px}.phase{display:grid;grid-template-columns:repeat(4,1fr);gap:5px;font-size:14px;color:#b5c9c7}.phase div{border-top:2px solid #546e6c;padding-top:8px}.phase b{display:block;color:#f5d397;font:15px/1.7 monospace}.phase .live{border-color:#ffd98f;color:#fff}article{display:grid;grid-template-columns:52px 1fr auto auto;gap:16px;align-items:center;padding:17px 0;border-bottom:1px solid #324143}article button{width:48px;padding:10px 0;border-radius:50%}article p{font-size:14px;margin:3px 0 0}article strong{font-size:17px}.wave{color:#86b4ad;width:130px;display:block}article time{font:13px monospace;color:#c0cfca;display:block;text-align:center;margin-top:5px}aside{background:#17272afa;position:fixed;bottom:0;left:0;right:0;border-top:1px solid #4e6762;padding:12px 4%;display:flex;flex-wrap:wrap;align-items:center;justify-content:center;gap:16px}audio{height:38px;width:min(420px,90vw)}details{margin-top:26px;color:#b7c6c4;overflow-wrap:anywhere}summary{cursor:pointer;color:#ebc98e}#now{min-width:180px}li{margin:.45em 0}@media(max-width:650px){article{grid-template-columns:42px 1fr auto;gap:10px}article button{width:40px;padding:7px 0}.dl{padding:7px 10px}.plot{display:none}header svg{width:48px}header{gap:12px}section{padding:16px}nav{gap:9px}nav button{padding:8px 10px}.phase{font-size:13px}aside{gap:7px;padding:7px}main{padding-bottom:150px}}
</style>
<main>
<header><svg viewBox="0 0 70 88" width="68" aria-hidden="true"><path d="M3 3H67V49Q64 70 35 85Q6 70 3 49Z" fill="#773e32" stroke="#e2bf83" stroke-width="2"/><path d="M17 24V14H24V20H31V14H39V20H46V14H53V24L49 29V50H41V41Q35 31 29 41V50H21V29Z" fill="#f2d699"/><path d="M16 57Q23 53 32 57T54 57M22 65Q28 62 35 65T48 65" stroke="#efd49c" fill="none" stroke-width="3"/></svg>
<div><small>封地之上　/　河湾庄园　 ·　选材草案 03</small><h1>东岸战报 · 战斗音效</h1></div></header>
<section><strong style="font-size:21px">听一轮交锋</strong>
<p>先听短战号，再留意拉弓声。听得出哪一次挡住了箭吗？</p>
<nav><button class="primary" data-id="guard">▶　新方案 · 盾挡</button><button data-id="hit">▶　新方案 · 未防守</button><button data-id="old">▶　现有音效对照</button></nav>
<div class="phase"><div><b>0.0 s</b>开战</div><div><b>1.0 s</b>预警</div><div><b>2.5 s</b>准备防守</div><div><b>4.0 s</b>齐射与破绽</div></div></section>
<p style="font-size:14px;margin-top:12px">按首轮时间点离线拼接，非实机录音。原版前三处复用急报，齐射后用增派人手声；新方案在齐射后 0.24 秒加一声短刃提示。两版均未混入配乐。</p>
@ROWS@
<details><summary>音源与许可　·　10 份 CC0 素材</summary><p>作品页标注 <a href="https://creativecommons.org/publicdomain/zero/1.0/" target="_blank" rel="noopener">CC0 1.0</a>。Freesound 使用作者页提供的高品质 MP3 预览，并非无损原录。素材经截取、变速、滤波、叠放与淡入淡出处理。仅来源链接需要联网。</p><ol>@REF@</ol><p>对照段另用工程已有的 Kenney RPG Audio 与 Interface Sounds（CC0）。</p></details>
</main>
<aside><span class="gold" id="now" aria-live="polite">选择一段试听</span><audio id="player" controls preload="none"></audio><button id="stop">停止</button></aside>
<script>
const clips=@DATA@;
const player=document.querySelector('#player'),now=document.querySelector('#now'),buttons=[...document.querySelectorAll('button[data-id]')],phase=[...document.querySelectorAll('.phase div')];
let current='';
function show(){
 buttons.forEach(b=>b.classList.toggle('on',!player.paused&&current===b.dataset.id));
 const i=[1,2.5,4,10].findIndex(t=>player.currentTime<t);
 phase.forEach((b,j)=>b.classList.toggle('live',!player.paused&&['guard','hit','old'].includes(current)&&i===j));
}
function link(id){return 'data:audio/wav;base64,'+clips[id][1]}
document.querySelectorAll('.dl').forEach(a=>a.href=link(a.dataset.id));
buttons.forEach(b=>b.onclick=()=>{
 let id=b.dataset.id;
 if(current===id&&!player.paused){player.pause();return}
 if(current!==id){current=id;player.src=link(id)}
 now.textContent=clips[id][0];
 player.play().catch(e=>{if(e.name!=='AbortError')now.textContent='请使用下方播放器重试'});
});
for(let event of ['timeupdate','pause','play','ended'])player.addEventListener(event,show);
document.querySelector('#stop').onclick=()=>{player.pause();if(current)player.currentTime=0;show()};
</script></html>
