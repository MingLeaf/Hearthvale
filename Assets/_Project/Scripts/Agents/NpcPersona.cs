using System;
using System.Collections.Generic;

namespace Hearthvale.Agents
{
    public sealed class NpcPersona
    {
        public string Personality { get; }
        public IReadOnlyList<string> Likes { get; }
        public IReadOnlyList<string> Dislikes { get; }
        public string SpeechStyle { get; }
        public IReadOnlyList<string> Traits { get; }
        public int PlayerInitialAffinity { get; }

        public NpcPersona(string personality, string[] likes, string[] dislikes, string speechStyle,
            string[] traits, int playerInitialAffinity)
        {
            if (string.IsNullOrWhiteSpace(personality)) throw new ArgumentException(nameof(personality));
            if (string.IsNullOrWhiteSpace(speechStyle)) throw new ArgumentException(nameof(speechStyle));
            if (playerInitialAffinity < 45 || playerInitialAffinity > 60)
                throw new ArgumentOutOfRangeException(nameof(playerInitialAffinity));
            Personality = personality;
            SpeechStyle = speechStyle;
            Likes = Tags(likes, nameof(likes));
            Dislikes = Tags(dislikes, nameof(dislikes));
            Traits = Tags(traits, nameof(traits));
            PlayerInitialAffinity = playerInitialAffinity;
        }

        private static IReadOnlyList<string> Tags(string[] values, string field)
        {
            if (values == null || values.Length < 2 || values.Length > 3) throw new ArgumentException(field);
            var tags = new string[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                var tag = values[i]?.Trim();
                if (string.IsNullOrEmpty(tag) || Array.IndexOf(tags, tag) >= 0) throw new ArgumentException(field);
                tags[i] = tag;
            }
            return Array.AsReadOnly(tags);
        }

        public static NpcPersona DefaultFor(string id)
        {
            switch (id)
            {
                case "npc.farmer.mira":
                    return new NpcPersona("话不多、务实、见人先笑一下熟了才多说，被夸会不好意思",
                        "勤快、踏实、安静".Split('、'), "爱吹牛、油滑".Split('、'),
                        "短句朴实，三句不离收成和天气，少客套", "务实、安静、勤快".Split('、'), 50);
                case "npc.blacksmith.bran":
                    return new NpcPersona("嗓门大、脾气直、心肠热、认死理、护短",
                        "爽快、热心、勤快".Split('、'), "斤斤计较、磨磨蹭蹭".Split('、'),
                        "直来直去，爱拿打铁打比方", "直爽、固执、热心".Split('、'), 55);
                case "npc.merchant.sela":
                    return new NpcPersona("精明、健谈、爱打听新鲜事，做事先算划不划算但讲信用",
                        "会说话、精明、勤快".Split('、'), "固执不听劝、闷葫芦".Split('、'),
                        "话密、条理清，爱用买卖打比方", "精明、健谈、勤快".Split('、'), 55);
                case "npc.tavernkeeper.owen":
                    return new NpcPersona("热心和气、见谁都招呼，见得多、嘴上打圆场心里有数",
                        "爱热闹、健谈、热心".Split('、'), "闷不吭声、死脑筋".Split('、'),
                        "慢条斯理，爱说“先坐下歇歇，喝口热的”，会接话圆场", "热心、健谈、爱热闹".Split('、'), 60);
                case "npc.woodcutter.tomas":
                    return new NpcPersona("安静慢热但直爽、不绕弯子、说话前先想一会儿",
                        "实在、直爽、安静".Split('、'), "话多聒噪、爱算计".Split('、'),
                        "句子短、慢半拍，偶尔冒出一句大实话", "安静、慢性子、直爽".Split('、'), 45);
                default:
                    return new NpcPersona("温和", new[] { "友善", "守信" }, new[] { "失信", "粗鲁" },
                        "自然短句", new[] { "温和", "守信" }, 50);
            }
        }
    }
}
