namespace PlayBarn
{
    public sealed class ExitDoor : Interactable
    {
        public override string Prompt => Words.Get("exit.prompt");
        public override void Use(FirstPerson player) => player.Game.EndFromExit();
    }

    public sealed class Readable : Interactable
    {
        public string TextKey;
        public override string Prompt => Words.Get("read.prompt");
        public override void Use(FirstPerson player) => player.Game.Say(TextKey, 6.9f);
    }
}
