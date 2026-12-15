using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SFM.Actions;

internal static class ActionExpressionFile
{
    // Slots shared with the live native face layer. The neck opening is managed
    // during playback but is outside the expression file's facial channels.
    internal static readonly (int Index, string Name)[] NativeChannels =
    {
        (0, "vrc.v_aa"),
        (3, "vrc.v_e"),
        (5, "vrc.v_ih"),
        (8, "vrc.v_oh"),
        (9, "vrc.v_ou"),
        (15, "vrc.blink (3.0)"),
        (19, "eye_close"),
        (20, "eye_close_L"),
        (21, "eye_close_R"),
        (25, "eye_joy"),
        (52, "eye_open"),
        (53, "eye_open_L"),
        (54, "eye_open_R"),
        (65, "eye_tare_L"),
        (67, "eye_tare 2"),
        (70, "eye_tare 3"),
        (73, "eye_under_up"),
        (74, "eye_under_up_L"),
        (75, "eye_under_up_R"),
        (76, "eye_under_up 2"),
        (77, "eye_under_up 2_L"),
        (78, "eye_under_up 2_R"),
        (79, "eye_under_down"),
        (80, "eye_under_down_L"),
        (81, "eye_under_down_R"),
        (84, "eye_under_down 2_R"),
        (85, "eye_under_tsuri"),
        (87, "eye_under_tsuri_R"),
        (88, "eye_under_tsuri 2"),
        (92, "eye_under_tare_L"),
        (94, "eye_under_tare 2"),
        (95, "eye_under_tare 2_L"),
        (115, "eyelid_up"),
        (116, "eyelid_up_L"),
        (117, "eyelid_up_R"),
        (118, "eyelid_down"),
        (119, "eyelid_down_L"),
        (120, "eyelid_down_R"),
        (121, "eyelid_head_up"),
        (122, "eyelid_head_up_L"),
        (124, "eyelid_head_down"),
        (125, "eyelid_head_down_L"),
        (126, "eyelid_head_down_R"),
        (130, "eyelid_center_up"),
        (131, "eyelid_center_up_L"),
        (132, "eyelid_center_up_R"),
        (133, "eyelid_center_down"),
        (134, "eyelid_center_down_L"),
        (135, "eyelid_center_down_R"),
        (142, "eyelid_tail_down"),
        (144, "eyelid_tail_down_R"),
        (201, "eye_neko"),
        (203, "eye_mukamuka"),
        (205, "eye_up"),
        (206, "eye_down"),
        (207, "eye_left"),
        (209, "eye_yori"),
        (210, "eye_gacha"),
        (242, "mouth_a"),
        (243, "mouth_i"),
        (244, "mouth_i (no tooth)"),
        (245, "mouth_i 2"),
        (247, "mouth_i 3"),
        (250, "mouth_e"),
        (252, "mouth_o"),
        (254, "mouth_grin_L"),
        (256, "mouth_grin (no tooth)_L"),
        (258, "mouth_grin 2_L"),
        (260, "mouth_awawa"),
        (261, "mouth_smile"),
        (262, "mouth_smile_L"),
        (264, "mouth_smile 2"),
        (265, "mouth_sad"),
        (268, "mouth_sad 2"),
        (270, "mouth_giza"),
        (273, "mouth_∧"),
        (275, "mouth_ω"),
        (279, "mouth_△"),
        (281, "mouth_~□"),
        (282, "mouth_~□ 2"),
        (284, "mouth_wide"),
        (287, "mouth_narrow"),
        (288, "mouth_narrow_L"),
        (289, "mouth_narrow_R"),
        (290, "mouth_tang"),
        (291, "mouth_tang_a"),
        (292, "mouth_tang_a 2"),
        (293, "mouth_tang_a 3 (dog)"),
        (296, "mouth_tang_down"),
        (298, "mouth_tang_narrow"),
        (301, "mouth_tang_long"),
        (302, "mouth_tang_short"),
        (310, "mouth_yodare_L"),
        (316, "mouth_yaeba_top (tooth)_x"),
        (318, "tooth_top_x"),
        (319, "tooth_under_x"),
        (330, "brow_sad"),
        (331, "brow_sad_L"),
        (332, "brow_sad_R"),
        (333, "brow_sad 2"),
        (336, "brow_trouble"),
        (338, "brow_trouble_R"),
        (339, "brow_trouble 2"),
        (340, "brow_trouble 2_L"),
        (342, "brow_nagomi"),
        (348, "brow_straight"),
        (354, "brow_tare"),
        (357, "brow_up"),
        (359, "brow_up_R"),
        (360, "brow_down"),
        (361, "brow_down_L"),
        (362, "brow_down_R"),
        (366, "brow_front"),
        (367, "brow_front_1"),
        (381, "nose_morph_up"),
        (384, "mouth_morph_up"),
        (385, "mouth_morph_down"),
        (408, "option_cheek 1"),
        (409, "option_cheek 2"),
        (410, "option_cheek 3"),
        (415, "option_tear_top 1"),
        (416, "option_tear_top 2"),
        (417, "option_tear_under_L 1"),
        (418, "option_tear_under_L 2"),
        (419, "option_tear_under_R"),
        (420, "option_sweat 1"),
        (421, "option_sweat 2"),
        (422, "option_sweat 3"),
        (423, "option_neck_hole_shrink"),
        (471, "青ざめ"),
    };
    static readonly Dictionary<string, int> faceChannels = NativeChannels
        .Where(channel => channel.Index != 423)
        .ToDictionary(channel => channel.Name, channel => channel.Index, StringComparer.Ordinal);

    internal static IReadOnlyDictionary<int, float> Load(ActionDefinition action, string packDirectory)
    {
        try { return LoadStrict(action, packDirectory); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException)
        {
            Plugin.LogSource?.LogWarning($"ACTION_EXPRESSION_REJECTED id={action.Id} file={action.ExpressionFile ?? "expression.json"} reason={error.Message}");
            return null;
        }
    }

    internal static IReadOnlyDictionary<int, float> LoadStrict(ActionDefinition action, string packDirectory)
    {
        if (!action.WriteFaceMorphs || action.ExpressionFile == "") return null;
        string filename = action.ExpressionFile ?? "expression.json";
        if (string.IsNullOrWhiteSpace(filename) || Path.IsPathRooted(filename) ||
            filename != Path.GetFileName(filename) || filename is "." or "..")
            throw new ArgumentException("expressionFile must name a file in the action directory");

        string path = Path.Combine(packDirectory, filename);
        if (action.ExpressionFile == null && !File.Exists(path)) return null;

        using var document = JsonDocument.Parse(File.ReadAllText(path));
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("An expression file must contain an object of BlendShape weights");

        var weights = new Dictionary<int, float>();
        foreach (var channel in document.RootElement.EnumerateObject())
        {
            if (!faceChannels.TryGetValue(channel.Name, out int index))
                throw new ArgumentException("Unknown or protected expression channel: " + channel.Name);
            if (channel.Value.ValueKind != JsonValueKind.Number || !channel.Value.TryGetSingle(out float weight)
                || !float.IsFinite(weight) || weight < 0 || !weights.TryAdd(index, weight))
                throw new ArgumentException("Invalid or duplicate expression weight: " + channel.Name);
        }
        return weights;
    }
}
