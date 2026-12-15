using System;

namespace MezhduParami
{
    // One instance per story. The sandbox uses its own instance, without the story clock.
    public sealed partial class SandboxState
    {
        internal int StoryShifts { get; private set; }

        internal bool ApplyActivity(ActivityDefinition activity, out string reason)
        {
            switch (activity.Id)
            {
                case "study": return Study(-activity.EnergyDelta, out reason);
                case "story.train": return Train(out reason);
                case "story.rehearse": return Rehearse(out reason);
            }
            Money += activity.MoneyDelta;
            if (activity.EnergyDelta < 0) energy.Spend(-activity.EnergyDelta);
            else if (activity.Id == "rest") energy.Rest(activity.EnergyDelta);
            else energy.Recover(activity.EnergyDelta);
            IntelligenceExperience = Math.Min(SkillExperienceLimit,
                IntelligenceExperience + Math.Max(0, activity.IntelligenceExperience));
            Readiness = Math.Clamp(Readiness + activity.ReadinessDelta, 0, 6);
            if (activity.IsWork)
            {
                if (StoryShifts == 0) GainExperience(FirstShiftExperience);
                StoryShifts++;
            }
            reason = "";
            return true;
        }

        internal void EndDay(bool skip, bool advance)
        {
            if (skip) energy.SkipSleep();
            else energy.Sleep();
            if (advance) DayNumber++;
        }

        [Serializable]
        internal sealed class ProgressData
        {
            public int money, day, readiness, experience, intelligence, strength, charisma;
            public int studyCount, trainingCount, speechCount, shifts;
            public int snacksBought, snacksUsed, courseLeft;
            public bool book, bookRead, guide, guideRead, course, drink;
            public EnergyReserve reserve;

            public bool Valid()
            {
                int limit = SkillLimitFor(CharacterLevelFor(experience));
                return day >= 1 && day <= 3 && money >= 0 && readiness >= 0 && readiness <= 6
                    && experience >= 0 && intelligence >= 0 && intelligence <= limit
                    && strength >= 0 && strength <= limit && charisma >= 0 && charisma <= limit
                    && studyCount >= 0 && studyCount <= 3 && trainingCount >= 0 && trainingCount <= 3
                    && speechCount >= 0 && speechCount <= 3 && shifts >= 0 && shifts <= day
                    && snacksUsed >= 0 && snacksUsed <= snacksBought && snacksBought <= 2
                    && courseLeft >= 0 && courseLeft <= (course ? TrainingCourseSessions : 0)
                    && (!bookRead || book) && (!guideRead || guide) && reserve != null && reserve.IsValid;
            }
        }

        internal ProgressData Capture() => new ProgressData
        {
            money = Money, day = DayNumber, readiness = Readiness, experience = Experience,
            intelligence = IntelligenceExperience, strength = StrengthExperience, charisma = CharismaExperience,
            studyCount = practiceCounts[0], trainingCount = practiceCounts[1], speechCount = practiceCounts[2],
            shifts = StoryShifts, snacksBought = SnacksBought, snacksUsed = SnacksUsed, drink = HasEnergyDrink,
            book = BookOwned, bookRead = BookRead, guide = CommunicationGuideOwned, guideRead = CommunicationGuideRead,
            course = TrainingCourseOwned, courseLeft = TrainingCourseRemaining, reserve = energy
        };

        internal static SandboxState Restore(ProgressData d) => new SandboxState
        {
            Money = d.money, DayNumber = d.day, Readiness = d.readiness, Experience = d.experience,
            IntelligenceExperience = d.intelligence, StrengthExperience = d.strength, CharismaExperience = d.charisma,
            practiceCounts = new[] { d.studyCount, d.trainingCount, d.speechCount }, StoryShifts = d.shifts,
            SnacksBought = d.snacksBought, SnacksUsed = d.snacksUsed, Snacks = d.snacksBought - d.snacksUsed,
            HasEnergyDrink = d.drink, BookOwned = d.book, BookRead = d.bookRead, CommunicationGuideOwned = d.guide,
            CommunicationGuideRead = d.guideRead, TrainingCourseOwned = d.course, TrainingCourseRemaining = d.courseLeft,
            energy = d.reserve
        };
    }
}
