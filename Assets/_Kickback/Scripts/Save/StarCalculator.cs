namespace Kickback.Save
{
    /// <summary>Pure C# star calculation rule: 1 for clear, 2 under silver, 3 under gold. Assist never locks stars.</summary>
    public static class StarCalculator
    {
        public static int CalculateStars(float clearTime, float goldTime, float silverTime)
        {
            if (clearTime <= goldTime) return 3;
            if (clearTime <= silverTime) return 2;
            return 1;
        }
    }
}
