# 1x 玩家速度回归 · 2026-12-13

正式 Village，Unity 2022.3.62f3c1，PlayMode 注入 W 或 W + Left Shift。从出生点加速至目标速度，测量随后最多 0.5 真实秒或约 2.5 米的 XZ 位移，除以累计未缩放帧时长。修复前两次分别先测走和跑，均触发超速断言。修复后同一次测试覆盖两种步态。

WorldRuntimeSession 将提交的日历秒差除以时钟初始化时的日历压缩率。1x 每真实秒推进 60 日历秒、1 实体模拟秒。暂停和倍率仍由统一时钟控制。

```
Logs\gait-before.xml passed=0 failed=1 skipped=0
GAIT sprint=False start=(0.51, 0.12, -43.26) end=(-2.15, 0.03, -40.10) distance=2.49923 realSeconds=0.019835 mps=126.000 calendarRate=60.000
Logs\sprint-before.xml passed=0 failed=1 skipped=0
GAIT sprint=True start=(0.51, 0.12, -43.26) end=(-3.10, 0.28, -38.96) distance=2.49964 realSeconds=0.008679 mps=288.000 calendarRate=60.000
Logs\gait-after.xml passed=15 failed=0 skipped=1
GAIT sprint=True start=(0.51, 0.12, -43.26) end=(-1.56, 0.03, -40.79) distance=2.40104 realSeconds=0.500216 mps=4.800 calendarRate=60.000
GAIT sprint=False start=(0.51, 0.12, -43.26) end=(-0.27, 0.07, -42.34) distance=1.05003 realSeconds=0.500014 mps=2.100 calendarRate=60.000
TIME_SCALE_DISTANCES 1x=0.3682; 2x=0.8936; 4x=1.9459; 10x=5.0995
Logs\gait-edit.xml passed=119 failed=0 skipped=26
```

倍率位移测试包含起步加速。PlayMode 默认跳过独立图形采集，本次未重拍。房屋、河岸、双桥、六区、17 锚点与动画手感随后已由用户在 2026-12-14 完成人工验收并确认全部通过。
