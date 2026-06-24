using Microsoft.Xna.Framework.Audio;
using PlayromaMusic.Audio.Engine;

namespace PlayromaMusic.Game.Audio;

public sealed class MonoGamePcmStreamer : IDisposable
{
    private readonly RealtimeAudioEngine _engine;
    private readonly DynamicSoundEffectInstance _sound;
    private readonly byte[] _silence;
    private int _bufferNeeded;
    private bool _disposed;
    private bool _endOfStreamSubmitted;

    public MonoGamePcmStreamer(RealtimeAudioEngine engine)
    {
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        _sound = new DynamicSoundEffectInstance(engine.SampleRate, AudioChannels.Stereo);
        _sound.BufferNeeded += OnBufferNeeded;
        _silence = new byte[engine.BufferFrames * 2 * sizeof(short)];
    }

    public int PendingBufferCount => _sound.PendingBufferCount;
    public SoundState State => _sound.State;

    public void Play()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _endOfStreamSubmitted = false;
        _engine.Play();
        Pump(force: true);
        if (_sound.State != SoundState.Playing)
        {
            _sound.Play();
        }
    }

    public void Pause()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _engine.Pause();
        if (_sound.State == SoundState.Playing)
        {
            _sound.Pause();
        }
    }

    public void Stop()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _endOfStreamSubmitted = false;
        _engine.Stop();
        _sound.Stop();
    }

    public void ResetQueuedAudio(bool resume)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _endOfStreamSubmitted = false;
        _sound.Stop();
        Interlocked.Exchange(ref _bufferNeeded, 1);
        if (resume)
        {
            Pump(force: true);
            _sound.Play();
        }
    }

    public void Update()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        AudioEngineDiagnostics diagnostics = _engine.GetDiagnostics();
        bool shouldPlay = diagnostics.TransportState == AudioTransportState.Playing;

        if (_endOfStreamSubmitted && _sound.PendingBufferCount == 0)
        {
            _endOfStreamSubmitted = false;
            _engine.Stop();
            _sound.Stop();
            return;
        }

        if (shouldPlay)
        {
            Pump(force: Interlocked.Exchange(ref _bufferNeeded, 0) != 0);
            if (_sound.State != SoundState.Playing)
            {
                _sound.Play();
            }
        }
        else if (diagnostics.TransportState == AudioTransportState.Paused && _sound.State == SoundState.Playing)
        {
            _sound.Pause();
        }
        else if (diagnostics.TransportState == AudioTransportState.Stopped && _sound.State != SoundState.Stopped)
        {
            _sound.Stop();
        }
    }

    public void Pump(bool force = false)
    {
        if (!force && _sound.PendingBufferCount > 2)
        {
            return;
        }

        while (_sound.PendingBufferCount < _engine.QueueTarget)
        {
            if (_engine.TryDequeuePcmBlock(out PreparedAudioBlock? block) && block is not null)
            {
                _sound.SubmitBuffer(block.Pcm16Stereo);
                _engine.ReportSubmittedBuffer();
                _endOfStreamSubmitted |= block.EndOfStream;
                continue;
            }

            if (_sound.PendingBufferCount == 0 && _engine.GetDiagnostics().TransportState == AudioTransportState.Playing)
            {
                _sound.SubmitBuffer(_silence);
                _engine.ReportUnderrun();
            }

            break;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _sound.BufferNeeded -= OnBufferNeeded;
        _sound.Stop();
        _sound.Dispose();
    }

    private void OnBufferNeeded(object? sender, EventArgs e) => Interlocked.Exchange(ref _bufferNeeded, 1);
}
