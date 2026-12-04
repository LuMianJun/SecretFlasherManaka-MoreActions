# 表情配置

在动作目录放一份 `expression.json`，播放器会自动读取。文件内直接写需要覆盖的 BlendShape 名称和权重。

```json
{
  "eye_close_L": 100,
  "mouth_smile": 70
}
```

通道名区分大小写。权重使用有限非负数字，`0` 会清掉该通道，`100` 是常用满权重。原版部分效果超过 100，可以保留原值。固定权重优先于同通道的动作曲线。其他通道沿用游戏内的表情叠加设置，开启叠加时继续保留原版表情。按 F 切换动作片段时沿用同一份表情，停播后交还控制。

## 按需改文件名

把表情文件改名为 `wink.json` 时，在 `action.json` 添加以下字段。

```json
{
  "expressionFile": "wink.json"
}
```

自定义文件也放在动作目录里。使用默认文件名时省略 `expressionFile`。空字符串只跳过固定表情文件，关闭 `writeFaceMorphs` 则将脸部全部交给原版。目录里没有默认文件时，动作照常播放。配置的表情文件缺失或内容有误时，日志记录 `ACTION_EXPRESSION_REJECTED`，动作继续播放。

## 可用的 129 个通道

下面的名称按原版 Manaka 的 BlendShape 列出。游戏的捏脸通道由原版控制。

- **VRChat 口型** `vrc.v_aa`, `vrc.v_e`, `vrc.v_ih`, `vrc.v_oh`, `vrc.v_ou`
- **VRChat 眨眼／视线** `vrc.blink (3.0)`
- **眼形** `eye_close`, `eye_close_L`, `eye_close_R`, `eye_joy`, `eye_open`, `eye_open_L`, `eye_open_R`, `eye_tare_L`, `eye_tare 2`, `eye_tare 3`, `eye_under_up`, `eye_under_up_L`, `eye_under_up_R`, `eye_under_up 2`, `eye_under_up 2_L`, `eye_under_up 2_R`, `eye_under_down`, `eye_under_down_L`, `eye_under_down_R`, `eye_under_down 2_R`, `eye_under_tsuri`, `eye_under_tsuri_R`, `eye_under_tsuri 2`, `eye_under_tare_L`, `eye_under_tare 2`, `eye_under_tare 2_L`
- **眼睑** `eyelid_up`, `eyelid_up_L`, `eyelid_up_R`, `eyelid_down`, `eyelid_down_L`, `eyelid_down_R`, `eyelid_head_up`, `eyelid_head_up_L`, `eyelid_head_down`, `eyelid_head_down_L`, `eyelid_head_down_R`, `eyelid_center_up`, `eyelid_center_up_L`, `eyelid_center_up_R`, `eyelid_center_down`, `eyelid_center_down_L`, `eyelid_center_down_R`, `eyelid_tail_down`, `eyelid_tail_down_R`
- **视线／瞳孔／高光** `eye_neko`, `eye_mukamuka`, `eye_up`, `eye_down`, `eye_left`, `eye_yori`, `eye_gacha`
- **嘴／舌／牙** `mouth_a`, `mouth_i`, `mouth_i (no tooth)`, `mouth_i 2`, `mouth_i 3`, `mouth_e`, `mouth_o`, `mouth_grin_L`, `mouth_grin (no tooth)_L`, `mouth_grin 2_L`, `mouth_awawa`, `mouth_smile`, `mouth_smile_L`, `mouth_smile 2`, `mouth_sad`, `mouth_sad 2`, `mouth_giza`, `mouth_∧`, `mouth_ω`, `mouth_△`, `mouth_~□`, `mouth_~□ 2`, `mouth_wide`, `mouth_narrow`, `mouth_narrow_L`, `mouth_narrow_R`, `mouth_tang`, `mouth_tang_a`, `mouth_tang_a 2`, `mouth_tang_a 3 (dog)`, `mouth_tang_down`, `mouth_tang_narrow`, `mouth_tang_long`, `mouth_tang_short`, `mouth_yodare_L`, `mouth_yaeba_top (tooth)_x`, `tooth_top_x`, `tooth_under_x`
- **眉毛** `brow_sad`, `brow_sad_L`, `brow_sad_R`, `brow_sad 2`, `brow_trouble`, `brow_trouble_R`, `brow_trouble 2`, `brow_trouble 2_L`, `brow_nagomi`, `brow_straight`, `brow_tare`, `brow_up`, `brow_up_R`, `brow_down`, `brow_down_L`, `brow_down_R`, `brow_front`, `brow_front_1`
- **脸型调整** `nose_morph_up`, `mouth_morph_up`, `mouth_morph_down`
- **脸部效果** `option_cheek 1`, `option_cheek 2`, `option_cheek 3`, `option_tear_top 1`, `option_tear_top 2`, `option_tear_under_L 1`, `option_tear_under_L 2`, `option_tear_under_R`, `option_sweat 1`, `option_sweat 2`, `option_sweat 3`
- **MMD 表情** `青ざめ`
