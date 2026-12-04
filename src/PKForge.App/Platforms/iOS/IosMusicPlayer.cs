using PKForge.Domain;

namespace PKForge.App;

/// <summary>
/// A silent background-music player, so the app boots without a media session.
/// </summary>
/// <remarks>
/// Stub. Phase 4 of the iOS port implements the real player over <c>AVAudioPlayer</c>;
/// until then the library is always empty, nothing plays, and every setting is ignored
/// rather than throwing — music is optional, so its absence must not block a screen.
/// </remarks>
public sealed class IosMusicPlayer : IMusicPlayer
{
    public IReadOnlyList<MusicTrack> Library => [];

    public bool IsPlaying => false;

    public bool IsOn => false;

    public int? CurrentIndex => null;

    public MusicOrder Order => MusicOrder.InOrder;

    public MusicPlace Place => MusicPlace.Menus;

    public bool Autostart => false;

    public int Volume => MusicPlaces.DefaultVolume;

    public int Add(IReadOnlyList<PickedDocument> documents) => 0;

    public void Remove(int index)
    {
    }

    public void Clear()
    {
    }

    public void Play()
    {
    }

    public void Pause()
    {
    }

    public void Skip()
    {
    }

    public void SetOrder(MusicOrder order)
    {
    }

    public void SetAutostart(bool on)
    {
    }

    public MusicSource SourceFor(MusicPlace place) => MusicSource.Default;

    public void SetSource(MusicPlace place, MusicSource source)
    {
    }

    public void EnterPlace(MusicPlace place)
    {
    }

    public void SetVolume(int volume)
    {
    }
}
