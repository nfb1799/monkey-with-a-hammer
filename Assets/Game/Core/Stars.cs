namespace MonkeyHammer.Core
{
    public static class Stars
    {
        /// <summary>One star for winning, and one more for each forest % that is reached.</summary>
        public static int For(bool won, float percent, float two, float three) =>
            !won ? 0 : percent >= three ? 3 : percent >= two ? 2 : 1;
    }
}
