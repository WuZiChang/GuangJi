using System;

namespace WallpaperJournal.Services
{
    public static class GreetingService
    {
        private static readonly Random Random = new Random(Guid.NewGuid().GetHashCode());
        private static string lastGreeting;

        private static readonly string[] MorningGreetings =
        {
            "早安，愿今天的阳光先照进你的心里。",
            "清晨的风很软，阳光很暖，把昨天的疲惫留在夜里。",
            "新的一天，不必匆忙，先让心慢慢亮起来。",
            "今天也请像阳光一样，照亮自己，也温暖途经的人。",
            "岁月温柔，时光安然，心怀热忱，万事皆安。",
            "愿今日的阳光照亮梦想，微风拂去烦恼。",
            "慢慢走，也会抵达。早安。",
            "Every morning is a quiet chance to begin again.",
            "Start gently. The day will meet you there.",
            "Good morning. Where would you like to wake up tomorrow?"
        };

        private static readonly string[] NoonGreetings =
        {
            "中午好，停下来吃一顿热饭，也是一种认真生活。",
            "日光正盛，愿你在忙碌里也给自己一小段空白。",
            "把上午的疲惫放下，下午还有新的风。",
            "不必事事圆满，恰到好处的停顿也很珍贵。",
            "午饭要好好吃，心事可以慢慢想。",
            "Take a moment to enjoy the midday light.",
            "A short walk might make a good lunch break.",
            "What caught your eye this morning?"
        };

        private static readonly string[] AfternoonGreetings =
        {
            "下午好，慢一点也没关系，你仍在向前。",
            "午后有光，愿你心里也有一处明亮。",
            "今天不必完美，把重要的那一小步走稳就好。",
            "日子不是赶路，偶尔抬起头看看天。",
            "愿这杯午后的光，替你把疲惫晒暖。",
            "Let the afternoon unfold one step at a time.",
            "Look up for a moment. How has the light changed?",
            "Which view would you keep from today?"
        };

        private static readonly string[] EveningGreetings =
        {
            "晚上好，今天辛苦到这里，剩下的交给夜风。",
            "夜色会收好疲惫，也会把安静还给你。",
            "黑夜不是空白，是宇宙给白天留下的余地。",
            "把未完成的事放到明天，今晚先好好休息。",
            "世界慢下来时，也请允许自己慢一点。",
            "深夜未眠也没关系，先和这一刻和解。",
            "Good evening. What would you like to remember?",
            "The day is winding down. Save a favorite moment.",
            "Time to close the day with a quiet view."
        };

        public static GreetingPeriod GetPeriod(DateTime time)
        {
            int hour = time.Hour;
            if (hour >= 5 && hour < 11)
            {
                return GreetingPeriod.Morning;
            }

            if (hour >= 11 && hour < 14)
            {
                return GreetingPeriod.Noon;
            }

            if (hour >= 14 && hour < 18)
            {
                return GreetingPeriod.Afternoon;
            }

            return GreetingPeriod.Evening;
        }

        public static string GetGreeting(DateTime time)
        {
            string[] greetings;
            switch (GetPeriod(time))
            {
                case GreetingPeriod.Morning:
                    greetings = MorningGreetings;
                    break;
                case GreetingPeriod.Noon:
                    greetings = NoonGreetings;
                    break;
                case GreetingPeriod.Afternoon:
                    greetings = AfternoonGreetings;
                    break;
                default:
                    greetings = EveningGreetings;
                    break;
            }

            greetings = Array.FindAll(greetings, text => (text[0] < 128) == L.IsEnglish);
            string selected;
            int attempts = 0;
            do
            {
                selected = greetings[Random.Next(greetings.Length)];
                attempts++;
            }
            while (greetings.Length > 1 &&
                   string.Equals(selected, lastGreeting, StringComparison.Ordinal) &&
                   attempts < 6);

            lastGreeting = selected;
            return selected;
        }
    }

    public enum GreetingPeriod
    {
        Morning,
        Noon,
        Afternoon,
        Evening
    }
}
