# Expression configuration

The player reads `expression.json` from the action folder automatically. List only the BlendShape names and weights you want to override.

```json
{
  "eye_close_L": 100,
  "mouth_smile": 70
}
```

Names are case-sensitive. Use finite nonnegative weights. A value of `0` clears the channel, and `100` is the usual full weight. Effects above 100 can keep their original weights. Fixed weights take priority over motion curves on the same channels. Other channels follow the expression overlay setting. With overlay on, they retain their native expressions. Pressing F to switch clips keeps the same fixed expression. Stopping returns control to the game.

## Override the filename

If the expression file is called `wink.json`, add this field to `action.json`.

```json
{
  "expressionFile": "wink.json"
}
```

Keep the file in the action folder. Omit `expressionFile` to use the default filename. An empty string skips only the fixed expression file, while turning off `writeFaceMorphs` leaves all facial animation to the game. An absent default file is skipped. An explicitly named but missing file or an invalid expression file logs `ACTION_EXPRESSION_REJECTED` and the action still plays.

## All 129 supported channels

These are the BlendShape names on the original Manaka model. The game retains control of face customization.

- **VRChat visemes** `vrc.v_aa`, `vrc.v_e`, `vrc.v_ih`, `vrc.v_oh`, `vrc.v_ou`
- **VRChat blink** `vrc.blink (3.0)`
- **Eye shapes** `eye_close`, `eye_close_L`, `eye_close_R`, `eye_joy`, `eye_open`, `eye_open_L`, `eye_open_R`, `eye_tare_L`, `eye_tare 2`, `eye_tare 3`, `eye_under_up`, `eye_under_up_L`, `eye_under_up_R`, `eye_under_up 2`, `eye_under_up 2_L`, `eye_under_up 2_R`, `eye_under_down`, `eye_under_down_L`, `eye_under_down_R`, `eye_under_down 2_R`, `eye_under_tsuri`, `eye_under_tsuri_R`, `eye_under_tsuri 2`, `eye_under_tare_L`, `eye_under_tare 2`, `eye_under_tare 2_L`
- **Eyelids** `eyelid_up`, `eyelid_up_L`, `eyelid_up_R`, `eyelid_down`, `eyelid_down_L`, `eyelid_down_R`, `eyelid_head_up`, `eyelid_head_up_L`, `eyelid_head_down`, `eyelid_head_down_L`, `eyelid_head_down_R`, `eyelid_center_up`, `eyelid_center_up_L`, `eyelid_center_up_R`, `eyelid_center_down`, `eyelid_center_down_L`, `eyelid_center_down_R`, `eyelid_tail_down`, `eyelid_tail_down_R`
- **Gaze and pupil effects** `eye_neko`, `eye_mukamuka`, `eye_up`, `eye_down`, `eye_left`, `eye_yori`, `eye_gacha`
- **Mouth, tongue and teeth** `mouth_a`, `mouth_i`, `mouth_i (no tooth)`, `mouth_i 2`, `mouth_i 3`, `mouth_e`, `mouth_o`, `mouth_grin_L`, `mouth_grin (no tooth)_L`, `mouth_grin 2_L`, `mouth_awawa`, `mouth_smile`, `mouth_smile_L`, `mouth_smile 2`, `mouth_sad`, `mouth_sad 2`, `mouth_giza`, `mouth_∧`, `mouth_ω`, `mouth_△`, `mouth_~□`, `mouth_~□ 2`, `mouth_wide`, `mouth_narrow`, `mouth_narrow_L`, `mouth_narrow_R`, `mouth_tang`, `mouth_tang_a`, `mouth_tang_a 2`, `mouth_tang_a 3 (dog)`, `mouth_tang_down`, `mouth_tang_narrow`, `mouth_tang_long`, `mouth_tang_short`, `mouth_yodare_L`, `mouth_yaeba_top (tooth)_x`, `tooth_top_x`, `tooth_under_x`
- **Brows** `brow_sad`, `brow_sad_L`, `brow_sad_R`, `brow_sad 2`, `brow_trouble`, `brow_trouble_R`, `brow_trouble 2`, `brow_trouble 2_L`, `brow_nagomi`, `brow_straight`, `brow_tare`, `brow_up`, `brow_up_R`, `brow_down`, `brow_down_L`, `brow_down_R`, `brow_front`, `brow_front_1`
- **Face shape** `nose_morph_up`, `mouth_morph_up`, `mouth_morph_down`
- **Face effects** `option_cheek 1`, `option_cheek 2`, `option_cheek 3`, `option_tear_top 1`, `option_tear_top 2`, `option_tear_under_L 1`, `option_tear_under_L 2`, `option_tear_under_R`, `option_sweat 1`, `option_sweat 2`, `option_sweat 3`
- **MMD expressions** `青ざめ`
