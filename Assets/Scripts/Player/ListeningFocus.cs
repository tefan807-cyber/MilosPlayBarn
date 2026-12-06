namespace PlayBarn
{
    internal sealed class ListeningFocus
    {
        private const float Duration = 4f;
        private const float Cooldown = 10f;
        private readonly BarnGame game;
        private float endsAt;
        private float readyAt;

        internal ListeningFocus(BarnGame game) => this.game = game;

        internal bool Active { get; private set; }
        internal float FootstepGain => Active ? 2f : 1f;
        internal float MusicGain => Active ? 0.25f : 1f;
        internal float SecondsLeft(float now) => Active ? endsAt - now : readyAt - now;

        internal bool TryStart(float now)
        {
            if (Active || now < readyAt)
                return false;
            endsAt = now + Duration;
            readyAt = endsAt + Cooldown;
            Active = true;
            game.RefreshMusic();
            return true;
        }

        internal void Tick(float now)
        {
            if (Active && now >= endsAt)
                Stop();
        }

        internal void Stop()
        {
            if (!Active)
                return;
            Active = false;
            game.RefreshMusic();
        }
    }
}
