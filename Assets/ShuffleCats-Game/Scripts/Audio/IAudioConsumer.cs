namespace ShuffleCats.Audio
{
    public interface IMeowAudio
    {
        void PlayMeow();
    }

    public interface IGameAudio
    {
        float MusicVolume { get; set; }
        float SfxVolume { get; set; }
        bool MusicOn { get; set; }
        bool SfxOn { get; set; }
        void PlayUIClick();
        void PlayWin();
        void PlayCoinBonus();
    }

    public interface IAudioConsumer
    {
        IGameAudio GameAudio { set; }
    }
}
