namespace PlayBarn
{
    internal sealed class PracticeCode
    {
        private const string Code = "2004";
        private int matched;
        private float deadline;

        // A potential first digit is held briefly so the code won't also switch CCTV channels.
        internal int Expire(float now)
        {
            if (matched == 0 || now < deadline)
                return 0;
            matched = 0;
            return 2;
        }

        internal int Accept(char digit, float now, out bool toggle)
        {
            toggle = false;
            if (digit == Code[matched])
            {
                matched++;
                deadline = now + (matched == 1 ? 0.68f : 1.6f);
                if (matched == Code.Length)
                {
                    matched = 0;
                    toggle = true;
                }
                return 0;
            }

            int failed = matched;
            matched = 0;
            if (digit == '2')
            {
                matched = 1;
                deadline = now + 0.68f;
            }
            if (digit >= '1' && digit <= '0' + OfficeCameras.Count && digit != '2')
                return digit - '0';
            return failed != 0 ? 2 : 0;
        }
    }
}
