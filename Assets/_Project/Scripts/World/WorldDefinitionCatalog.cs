using System.Collections.Generic;
using DeadlineRush.Core;
using DeadlineRush.Systems;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Cung cấp định nghĩa ActionDefinition và GameEventDefinition mặc định theo spec mục 2.2 & 2.5
    /// khi chưa gán sẵn asset ScriptableObject trong Inspector.
    /// </summary>
    public static class WorldDefinitionCatalog
    {
        public const string FlagLibraryNightSearched = "flag_library_night_searched";
        public const string FlagSecretAreaOpened = "flag_secret_area_opened";

        private static readonly Dictionary<string, ActionDefinition> CachedActions = new Dictionary<string, ActionDefinition>();

        /// <summary>
        /// Tạo hoặc lấy ActionDefinition theo actionId chuẩn của game.
        /// </summary>
        public static ActionDefinition GetOrCreateAction(string actionId)
        {
            if (string.IsNullOrEmpty(actionId))
            {
                return null;
            }

            if (CachedActions.TryGetValue(actionId, out ActionDefinition existing) && existing != null)
            {
                return existing;
            }

            ActionDefinition def = ScriptableObject.CreateInstance<ActionDefinition>();
            def.hideFlags = HideFlags.DontSave;

            switch (actionId)
            {
                case "act_code":
                    def.actionId = "act_code";
                    def.displayName = "Code đồ án";
                    def.minutes = 20;
                    def.dEnergy = -15;
                    def.dStress = 3;
                    def.dProgress = 15;
                    def.requiredArea = AreaId.Dorm;
                    def.requiresArea = true;
                    break;

                case "act_research":
                    def.actionId = "act_research";
                    def.displayName = "Tìm tài liệu";
                    def.minutes = 15;
                    def.dEnergy = -5;
                    def.dStress = 2;
                    def.dProgress = 5;
                    def.requiredArea = AreaId.Library;
                    def.requiresArea = true;
                    break;

                case "act_eat":
                    def.actionId = "act_eat";
                    def.displayName = "Ăn uống";
                    def.minutes = 15;
                    def.dEnergy = 20;
                    def.dStress = -5;
                    def.dProgress = 0;
                    def.requiredArea = AreaId.Canteen;
                    def.requiresArea = true;
                    break;

                case "act_rest":
                    def.actionId = "act_rest";
                    def.displayName = "Nghỉ ngơi";
                    def.minutes = 30;
                    def.dEnergy = 30;
                    def.dStress = -10;
                    def.dProgress = 0;
                    def.requiredArea = AreaId.Dorm;
                    def.requiresArea = true;
                    break;

                case "act_explore":
                    def.actionId = "act_explore";
                    def.displayName = "Khám phá";
                    def.minutes = 15;
                    def.dEnergy = -5;
                    def.dStress = 2;
                    def.dProgress = 0;
                    def.requiresArea = false;
                    break;

                case "act_explore_lab":
                    def.actionId = "act_explore_lab";
                    def.displayName = "Kiểm tra máy phòng Lab";
                    def.minutes = 15;
                    def.dEnergy = -8;
                    def.dStress = 3;
                    def.dProgress = 0;
                    def.requiredArea = AreaId.Lab;
                    def.requiresArea = true;
                    break;

                case "act_dialogue":
                    def.actionId = "act_dialogue";
                    def.displayName = "Trò chuyện";
                    def.minutes = 5;
                    def.dEnergy = 0;
                    def.dStress = -2;
                    def.dProgress = 0;
                    def.requiresArea = false;
                    break;

                default:
                    def.actionId = "act_inspect";
                    def.displayName = "Kiểm tra";
                    def.minutes = 0;
                    def.dEnergy = 0;
                    def.dStress = 0;
                    def.dProgress = 0;
                    def.requiresArea = false;
                    break;
            }

            CachedActions[actionId] = def;
            return def;
        }

        /// <summary>
        /// Tạo danh sách sự kiện E01–E10 theo bảng 2.5 của tài liệu đặc tả.
        /// (EventDirector dùng logic AND cho mảng conditions, nên điều kiện OR được tách thành 2 entry cùng eventId với once = true).
        /// </summary>
        public static List<GameEventDefinition> CreateDefaultGameEvents()
        {
            var list = new List<GameEventDefinition>();

            // E01: (progress >= 30 || minute >= 120) && InArea(Dorm)
            list.Add(CreateEvent(
                "E01", "Bất thường đầu tiên (Tiến độ)", 30, true, 0,
                null, false, null, null, false,
                new Condition { type = ConditionType.ProgressMin, intValue = 30 },
                new Condition { type = ConditionType.InArea, areaValue = AreaId.Dorm }));

            list.Add(CreateEvent(
                "E01", "Bất thường đầu tiên (Thời gian)", 30, true, 0,
                null, false, null, null, false,
                new Condition { type = ConditionType.TimeRange, intValue = GameConfig.Phase2Start },
                new Condition { type = ConditionType.InArea, areaValue = AreaId.Dorm }));

            // E02: progress >= 50 -> Stress +7 (PhoneUI lắng nghe OnGameEventTriggered("E02"))
            list.Add(CreateEvent(
                "E02", "Tin nhắn bí ẩn", 50, true, 7,
                null, false, null, null, false,
                new Condition { type = ConditionType.ProgressMin, intValue = 50 }));

            // E03: progress >= 70 -> NPC đổi lời
            list.Add(CreateEvent(
                "E03", "NPC đổi lời", 40, true, 0,
                null, false, null, null, false,
                new Condition { type = ConditionType.ProgressMin, intValue = 70 }));

            // E04: (progress >= 85 || stress >= 81) && InArea(Hallway) -> Stress +15
            list.Add(CreateEvent(
                "E04", "Tiếng gõ cửa (Tiến độ)", 60, true, 15,
                null, false, null, "knock_e04", false,
                new Condition { type = ConditionType.ProgressMin, intValue = 85 },
                new Condition { type = ConditionType.InArea, areaValue = AreaId.Hallway }));

            list.Add(CreateEvent(
                "E04", "Tiếng gõ cửa (Stress)", 60, true, 15,
                null, false, null, "knock_e04", false,
                new Condition { type = ConditionType.StressMin, intValue = GameConfig.StressCritical },
                new Condition { type = ConditionType.InArea, areaValue = AreaId.Hallway }));

            // E05: (progress >= 85 || stress >= 81) && InArea(Hallway) -> Stress +15
            list.Add(CreateEvent(
                "E05", "Bóng người hành lang (Tiến độ)", 59, true, 15,
                null, false, null, "hallway_shadow", false,
                new Condition { type = ConditionType.ProgressMin, intValue = 85 },
                new Condition { type = ConditionType.InArea, areaValue = AreaId.Hallway }));

            list.Add(CreateEvent(
                "E05", "Bóng người hành lang (Stress)", 59, true, 15,
                null, false, null, "hallway_shadow", false,
                new Condition { type = ConditionType.StressMin, intValue = GameConfig.StressCritical },
                new Condition { type = ConditionType.InArea, areaValue = AreaId.Hallway }));

            // E06: progress >= 95 || (stress >= 81 && InArea(Lab)) -> Stress +10
            list.Add(CreateEvent(
                "E06", "Máy tự mở ATTEMPT (Tiến độ)", 70, true, 10,
                null, false, null, null, false,
                new Condition { type = ConditionType.ProgressMin, intValue = 95 }));

            list.Add(CreateEvent(
                "E06", "Máy tự mở ATTEMPT (Lab Stress)", 70, true, 10,
                null, false, null, null, false,
                new Condition { type = ConditionType.StressMin, intValue = GameConfig.StressCritical },
                new Condition { type = ConditionType.InArea, areaValue = AreaId.Lab }));

            // E07: progress == 100
            list.Add(CreateEvent(
                "E07", "Project Completed", 80, true, 0,
                null, false, null, null, false,
                new Condition { type = ConditionType.ProgressMin, intValue = 100 }));

            // E08: minute >= 240 && InArea(Library) && HasFlag(searched_library) -> clue_core_passcode
            list.Add(CreateEvent(
                "E08", "Tìm thấy mật mã 2728", 45, true, 0,
                ClueSystem.CluePasscode, true, null, "library_search", false,
                new Condition { type = ConditionType.TimeRange, intValue = GameConfig.Phase3Start },
                new Condition { type = ConditionType.InArea, areaValue = AreaId.Library },
                new Condition { type = ConditionType.HasFlag, stringValue = FlagLibraryNightSearched }));

            // E09: HasClue(clue_core_passcode) && HasFlag(secret_area_opened) -> xác nhận mở Khu vực bí mật
            list.Add(CreateEvent(
                "E09", "Mở Khu vực bí mật", 45, true, 0,
                null, false, null, null, false,
                new Condition { type = ConditionType.HasClue, stringValue = ClueSystem.CluePasscode },
                new Condition { type = ConditionType.HasFlag, stringValue = FlagSecretAreaOpened }));

            // E10: minute >= 350 && CoreClueCount == 3 && secretAreaOpened
            list.Add(CreateEvent(
                "E10", "Lựa chọn cuối cùng", 100, true, 0,
                null, false, null, null, true,
                new Condition { type = ConditionType.TimeRange, intValue = GameConfig.TrueEndingWindowMinute },
                new Condition { type = ConditionType.CoreClueCountMin, intValue = GameConfig.RequiredCoreClueCount },
                new Condition { type = ConditionType.HasFlag, stringValue = FlagSecretAreaOpened }));

            // E11: Cảnh báo mốc giờ từ 22:00 (240 phút) trở đi
            list.Add(CreateEvent(
                "E11", "Cảnh báo mốc giờ", 20, true, 0,
                null, false, null, null, false,
                new Condition { type = ConditionType.TimeRange, intValue = GameConfig.Phase3Start }));

            return list;
        }

        private static GameEventDefinition CreateEvent(
            string id,
            string eventName,
            int priority,
            bool once,
            int stressDelta,
            string clueRewardId,
            bool clueIsCore,
            string flagToSet,
            string dialogueGroupId,
            bool dialogueIsMandatory,
            params Condition[] conditions)
        {
            GameEventDefinition evt = ScriptableObject.CreateInstance<GameEventDefinition>();
            evt.hideFlags = HideFlags.DontSave;
            evt.eventId = id;
            evt.eventName = eventName;
            evt.priority = priority;
            evt.once = once;
            evt.stressDelta = stressDelta;
            evt.clueRewardId = clueRewardId;
            evt.clueIsCore = clueIsCore;
            evt.flagToSet = flagToSet;
            evt.dialogueGroupId = dialogueGroupId;
            evt.dialogueIsMandatory = dialogueIsMandatory;
            evt.conditions = conditions;
            return evt;
        }
    }
}
