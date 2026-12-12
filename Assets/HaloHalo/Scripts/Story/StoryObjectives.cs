namespace HaloHaloRush
{
    public enum StoryStep
    {
        TalkToNena = 0,
        FindLevel1 = 1,
        FindLevel2 = 2,
        FindLevel3 = 3,
        FindLevel4 = 4,
        FindSecret = 5,
        ReturnToNena = 6,
        Finished = 7
    }

    public static class StoryObjectives
    {
        public const string NarratorName = "Tagapagsalaysay";
        public const string NenaName = "Tita Nena";
        public const string TitoName = "Tito Berto";

        public static readonly string[] IntroLines =
        {
            "Bukas na ang pista sa baryo! Pero may malaking problema: nawawala ang mga sangkap para sa pinakahihintay na Halo-Halo."
        };

        public static readonly string[] NenaIntroLines =
        {
            "Naku, kaibigan! Wala nang pinipig, nata de coco, mangga, ube, at saging ang tindahan ko. Walang Halo-Halo ang pista kung walang sangkap!",
            "Tulungan mo ako. Maglibot ka sa baryo at hanapin ang mga daan papunta sa iba't ibang lugar. Dalhin mo rito ang lahat ng sangkap bago magsimula ang pista!",
            "Magsimula ka sa Baryo sa Umaga, sa may palayan. Hanapin mo ang bahay na may kawayang bakod."
        };

        public const string EndingLine = "Salamat, kaibigan! Ikaw ang bayani ng pista! Tara, kainan na!";
        public const string NenaProgressLine = "Ano, may nakuha ka na bang sangkap? Ilagay mo rito sa tindahan, para makita nating lahat.";
        public const string TitoFirstLine = "Magandang umaga, kaibigan! Hinahanap mo ba ang Baryo sa Umaga? Nandoon sa may palayan, malapit sa malaking kamalig. Sundan mo ang landas na may mga sako ng bigas.";
        public const string TitoAfterLevel1Line = "Aba, magaling ka! Ang susunod? Hanapin mo ang Baybayin. Sundan mo ang simoy ng hangin mula sa dagat.";
        public const string TitoGenericLine = "Ingat sa daan, kaibigan! Huwag kang magmadali, malayo pa ang pista.";

        public static readonly string[] GenericGreetings =
        {
            "Magandang araw, kaibigan!",
            "Kumusta ka? Ang ganda ng panahon ngayon!",
            "Masaya ang pista bukas, sana makarating ka!",
            "Mag-ingat ka sa paglalakad, ha!"
        };

        public static StoryStep Current
        {
            get
            {
                if (!StorySave.TalkedToNena) return StoryStep.TalkToNena;
                for (int level = 1; level <= HubSave.MainLevelCount; level++)
                    if (!HubSave.LevelWon(level)) return (StoryStep)level;
                if (!HubSave.LevelWon(HubSave.SecretLevel)) return StoryStep.FindSecret;
                if (!StorySave.EndingSeen) return StoryStep.ReturnToNena;
                return StoryStep.Finished;
            }
        }

        public static int TargetLevel(StoryStep step)
        {
            switch (step)
            {
                case StoryStep.FindLevel1: return 1;
                case StoryStep.FindLevel2: return 2;
                case StoryStep.FindLevel3: return 3;
                case StoryStep.FindLevel4: return 4;
                case StoryStep.FindSecret: return HubSave.SecretLevel;
                default: return 0;
            }
        }

        public static string Objective(StoryStep step)
        {
            switch (step)
            {
                case StoryStep.TalkToNena: return "Kausapin si Tita Nena sa Halo-Halo shop.";
                case StoryStep.FindLevel1: return "Hanapin ang daan papuntang Baryo sa Umaga.";
                case StoryStep.FindLevel2: return "Magaling! Nakuha mo na ang pinipig. Hanapin naman ang daan papuntang Baybayin. Sundan ang simoy ng hangin mula sa dagat.";
                case StoryStep.FindLevel3: return "Hanapin ang Palengke Panic. Sundan ang ingay ng mga tindera.";
                case StoryStep.FindLevel4: return "Hanapin ang Barangay Fiesta. Sundan ang mga banderitas.";
                case StoryStep.FindSecret: return "May natitira pang daan na nakatago. Maglibot at hanapin ang lihim na pasukan.";
                case StoryStep.ReturnToNena: return "Dalhin ang lahat ng sangkap kay Tita Nena.";
                default: return "Tapos na! Maligayang pista, bayani ng baryo!";
            }
        }

        public static string Hint(StoryStep step)
        {
            switch (step)
            {
                case StoryStep.TalkToNena: return "Hinahanap ka ni Tita Nena! Nandoon siya sa Halo-Halo shop, malapit sa gitna ng baryo.";
                case StoryStep.FindLevel1: return "Ang Baryo sa Umaga? Nandoon sa may palayan, malapit sa malaking kamalig. Sundan mo ang landas na may mga sako ng bigas.";
                case StoryStep.FindLevel2: return "Ang Baybayin? Hanapin mo kung saan may mga niyog at bangka.";
                case StoryStep.FindLevel3: return "Ang Palengke? Naku, maingay doon! Sundan mo ang amoy ng prutas.";
                case StoryStep.FindLevel4: return "Ang Barangay Fiesta? Hanapin mo ang mga banderitas na nakasabit sa daan.";
                case StoryStep.FindSecret: return "May alamat dito sa baryo. Kung saan nagtatago ang liwanag ng pista, doon ang huling daan.";
                case StoryStep.ReturnToNena: return "Ang dami mong dala! Dalhin mo na kay Tita Nena sa Halo-Halo shop.";
                default: return null;
            }
        }

        public static bool HasDirections(StoryStep step) => step >= StoryStep.FindLevel1 && step <= StoryStep.FindSecret;
    }
}
