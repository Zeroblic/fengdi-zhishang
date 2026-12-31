// 第二阶段独立纸面枚举，非 Unity 输出。node 战术联动首轮枚举_V0.1.js
// 东岸 6 对 6，无科技、无短缺。首轮除第8拍可防守和第9~12拍可奇袭外均进攻。
// 本例双方都在人数曲线首段，有效兵力=当前军力/15，所以倍率=0.7+当前军力/300。
function compare(guard, raid) {
    const chance = guard ? 0.75 : 0.35;
    const rows = [];
    // 每一位表示一次奇袭的成败。逐路径累加概率，不进行随机采样。
    for (let bits = 0; bits < (1 << raid); bits++) {
        let ours = 90, enemy = 90, weight = 1, score = 0, outcome;
        for (let tick = 1; tick <= 16; tick++) {
            let dealt = tick <= 4 ? 3.5 : tick < 8 ? 2 : 3;
            let taken = tick <= 4 ? 3 : 2;
            if (tick === 8) {
                dealt = guard ? 1 : 3;
                taken = guard ? 2 : 6;
            }
            if (tick > 8 && tick <= 8 + raid) {
                const success = (bits & (1 << (tick - 9))) !== 0;
                weight *= success ? chance : 1 - chance;
                score += success ? 1 : -1;
                dealt = success ? 5 : 1;
                if (!success) taken *= 1.5;
            }
            if (tick === 13) {
                if (score !== 0) outcome = score > 0 ? "溃逃" : "失稳";
                else if (enemy <= 30) outcome = "溃逃";
                else outcome = 4 - raid >= 2 ? "冲锋" : "对峙";
            }
            if (tick > 12) {
                dealt = outcome === "冲锋" ? 3.5 : outcome === "对峙" ? 2 : 3;
                taken = outcome === "溃逃" ? 1.5 : outcome === "失稳" ? 3 : 2;
            }
            const loss = taken * (0.7 + enemy / 300);
            enemy -= dealt * (0.7 + ours / 300);
            ours -= loss;
        }
        rows.push({weight, ours, enemy, outcome});
    }
    const avg = fn => rows.reduce((sum, row) => sum + row.weight * fn(row), 0);
    return { guard, raid, ours: avg(x => x.ours), enemy: avg(x => x.enemy),
        lead: avg(x => x.ours - x.enemy), risk: avg(x => x.outcome === "失稳"),
        break: avg(x => x.outcome === "溃逃") };
}
for (const guard of [true, false]) {
    for (let raids = 0; raids <= 4; raids++) console.log(JSON.stringify(compare(guard, raids)));
}
