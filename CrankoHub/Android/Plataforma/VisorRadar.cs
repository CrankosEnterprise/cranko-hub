using Android.Content;
using Android.Media;
using Android.Media.Session;
using Android.OS;
using Android.Util;
using Android.Views;
using CrankoHub.Models;

namespace CrankoHub.Services;

/// <summary>
/// O aviso de radar também no visor da central, pelo Bluetooth (AVRCP). Só enquanto a pílula do <see cref="RadarCarroService"/>
/// está valendo: o CrankoHub abre o próprio controle de mídia (<see cref="MediaSession"/>) e escreve o radar no título, no artista
/// e no álbum; a central mostra esses textos como se fossem da música. Passou o radar, solta o visor e a central volta à música.
/// <para>
/// Mesmo truque da versão de 06/11/2026 (rota no visor, testada na Pioneer AVH-X2550BT): o Android manda ao visor o app que
/// <b>começou a tocar por último</b>, então o CrankoHub toca um áudio mudo sem pedir o foco de áudio (a música não pausa).
/// Se o Spotify trocar de música no meio do aviso, ele pega o visor de volta: o áudio mudo recomeça a cada 10 s para retomar.
/// </para>
/// Só pega o visor com o Bluetooth de áudio conectado e com <b>música já tocando</b> no celular: tocar áudio com a central no
/// rádio podia fazê-la trocar para o Bluetooth. Os botões da central, enquanto o visor é nosso, vão para o Spotify.
/// Log no logcat "CrankoHub.Visor".
/// </summary>
public sealed class VisorRadar
{
    private const string Tag = "CrankoHub.Visor";
    private const string Spotify = "com.spotify.music";
    private const string IdTeste = "teste-visor";

    private static readonly TimeSpan Retomar = TimeSpan.FromSeconds(10);

    private static Context Ctx => global::Android.App.Application.Context;

    private readonly Handler _principal = new(Looper.MainLooper!);
    private MediaSession? _sessao;
    private AudioTrack? _mudo;
    private DateTime _mudoDesde;
    private (string Titulo, string Artista, string Album)? _enviado;

    /// <summary>O visor está com o CrankoHub agora.</summary>
    public bool Ligado => _sessao is not null;

    /// <summary>O botão "Testar no visor" está rodando: o GPS não mexe no visor até acabar.</summary>
    public bool Testando { get; private set; }

    /// <summary>
    /// Chamado pelo <see cref="RadarCarroService"/> a cada posição do GPS (e quando o aviso some pelo tempo).
    /// <paramref name="radar"/> null = sem aviso agora: solta o visor.
    /// </summary>
    public void Atualizar(RadarProximo? radar, double kmhAgora, bool opcaoLigada)
    {
        if (Testando) return;
        if (radar is null || !opcaoLigada) Soltar();
        else Mostrar(radar, kmhAgora);
    }

    // ===== Teste (engrenagem do Carro) =====

    /// <summary>
    /// Mostra um radar de mentira (60 km/h, de 500 m até "agora") por uns 12 s e solta.
    /// Devolve null se começou, ou o motivo de não dar para testar agora.
    /// </summary>
    public string? Testar()
    {
        if (Testando) return null;
        if (Ligado) return "Já tem um radar de verdade no visor agora.";
        if (!TemBluetooth()) return "Conecte o celular no Bluetooth do carro e teste de novo.";
        if (!MusicaTocando()) return "Dê play numa música no celular e teste de novo: o visor só é usado com música tocando.";
        Testando = true;
        Log.Info(Tag, "Teste: começou");
        var radar = new RadarSp(IdTeste, 0, 0, 60, null);
        for (var i = 0; i <= 10; i++)
        {
            var metros = 500 - i * 50;
            _principal.PostDelayed(() => Mostrar(new RadarProximo(radar, metros), 0, forcar: true), i * 1000L);
        }
        _principal.PostDelayed(() =>
        {
            Testando = false;
            Soltar();
            Log.Info(Tag, "Teste: acabou");
        }, 12_000);
        return null;
    }

    // ===== Pegar e soltar o visor =====

    private void Mostrar(RadarProximo radar, double kmhAgora, bool forcar = false)
    {
        if (_sessao is null)
        {
            if (!forcar && (!TemBluetooth() || !MusicaTocando())) return;
            if (!Ligar()) return;
        }
        else if (DateTime.Now - _mudoDesde >= Retomar)
        {
            // O novo começa antes de o antigo parar: o visor não fica sem dono nem por um instante
            var antigo = _mudo;
            _mudo = null;
            Audio(true);
            Parar(antigo);
        }
        Enviar(Textos(radar, kmhAgora));
    }

    public void Soltar()
    {
        if (_sessao is null) return;
        Audio(false);
        try
        {
            _sessao.Active = false;
            _sessao.Release();
        }
        catch { }
        _sessao = null;
        _enviado = null;
        Log.Info(Tag, "Visor solto (volta para a música)");
    }

    private bool Ligar()
    {
        try
        {
            var sessao = new MediaSession(Ctx, "CrankoHubRadar");
            sessao.SetCallback(new Retorno());
            sessao.SetPlaybackState(new PlaybackState.Builder()
                .SetActions(PlaybackState.ActionPlay | PlaybackState.ActionPause | PlaybackState.ActionPlayPause |
                            PlaybackState.ActionSkipToNext | PlaybackState.ActionSkipToPrevious | PlaybackState.ActionStop)!
                .SetState(PlaybackStateCode.Playing, 0, 1f)!
                .Build());
            sessao.Active = true;
            _sessao = sessao;
        }
        catch (Exception ex)
        {
            Log.Warn(Tag, $"Controle de mídia: {ex.Message}");
            return false;
        }
        Audio(true);
        Log.Info(Tag, "Visor pego para o aviso de radar");
        return true;
    }

    // ===== Textos =====

    /// <summary>Título "Radar 60 km/h · 350 m", artista com a sua velocidade, álbum com o nome do app.</summary>
    private static (string Titulo, string Artista, string Album) Textos(RadarProximo radar, double kmhAgora)
    {
        var tipo = radar.Radar.Lombada ? "Lombada" : "Radar";
        var limite = radar.Radar.Kmh is { } k ? $" {k} km/h" : "";
        var metros = radar.Metros < 50 ? "agora" : $"{Math.Round(radar.Metros / 10) * 10:0} m";
        var voce = (int)Math.Round(kmhAgora);
        var artista = radar.Radar.Id == IdTeste ? "Teste do visor"
            : voce < 5 ? "Radar à frente"
            : radar.Radar.Kmh is { } l && kmhAgora > l + 2 ? $"REDUZA: você a {voce} km/h"
            : $"Você a {voce} km/h";
        return ($"{tipo}{limite} · {metros}", artista, "CrankoHub · aviso de radar");
    }

    private void Enviar((string Titulo, string Artista, string Album) t)
    {
        if (_sessao is null || t == _enviado) return;
        _enviado = t;
        try
        {
            _sessao.SetMetadata(new MediaMetadata.Builder()
                .PutString(MediaMetadata.MetadataKeyTitle, t.Titulo)!
                .PutString(MediaMetadata.MetadataKeyArtist, t.Artista)!
                .PutString(MediaMetadata.MetadataKeyAlbum, t.Album)!
                .PutString(MediaMetadata.MetadataKeyGenre, "Radar")! // a linha com a guitarra na Pioneer
                .PutString(MediaMetadata.MetadataKeyDisplayTitle, t.Titulo)!
                .PutString(MediaMetadata.MetadataKeyDisplaySubtitle, t.Artista)!
                .PutLong(MediaMetadata.MetadataKeyDuration, 0)!
                .Build());
        }
        catch (Exception ex)
        {
            Log.Warn(Tag, $"Texto: {ex.Message}");
        }
    }

    // ===== Condições =====

    private static bool TemBluetooth()
    {
        try
        {
            var audio = (AudioManager)Ctx.GetSystemService(Context.AudioService)!;
            return audio.GetDevices(GetDevicesTargets.Outputs)?.Any(d => d.Type == AudioDeviceType.BluetoothA2dp) == true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Algum app tocando música agora (o bipe do radar toca como navegação e não conta).</summary>
    private static bool MusicaTocando()
    {
        try
        {
            var audio = (AudioManager)Ctx.GetSystemService(Context.AudioService)!;
            if (!OperatingSystem.IsAndroidVersionAtLeast(26)) return audio.IsMusicActive;
            foreach (var c in audio.ActivePlaybackConfigurations ?? [])
                if (c.AudioAttributes?.Usage == AudioUsageKind.Media) return true;
            return false;
        }
        catch
        {
            return false;
        }
    }

    // ===== Áudio mudo (faz o Android tratar o CrankoHub como o player que começou a tocar por último) =====

    private void Audio(bool ligar)
    {
        if (ligar == (_mudo is not null)) return;
        if (!ligar)
        {
            Parar(_mudo);
            _mudo = null;
            return;
        }
        try
        {
            const int taxa = 44100, bytes = taxa * 4; // 1 s de estéreo 16 bits, repetido sem fim
            var faixa = new AudioTrack.Builder()
                .SetAudioAttributes(new AudioAttributes.Builder().SetUsage(AudioUsageKind.Media)!.SetContentType(AudioContentType.Music)!.Build()!)
                .SetAudioFormat(new AudioFormat.Builder().SetEncoding(global::Android.Media.Encoding.Pcm16bit)!.SetSampleRate(taxa)!.SetChannelMask(ChannelOut.Stereo)!.Build()!)
                .SetTransferMode(AudioTrackMode.Static)
                .SetBufferSizeInBytes(bytes)
                .Build();
            faixa.Write(new byte[bytes], 0, bytes);
            faixa.SetLoopPoints(0, bytes / 4, -1);
            faixa.Play(); // sem pedir o foco de áudio: a música segue tocando
            _mudo = faixa;
            _mudoDesde = DateTime.Now;
        }
        catch (Exception ex)
        {
            Log.Warn(Tag, $"Áudio mudo: {ex.Message}");
        }
    }

    private static void Parar(AudioTrack? faixa)
    {
        if (faixa is null) return;
        try
        {
            faixa.Stop();
            faixa.Release();
        }
        catch { }
    }

    // ===== Botões da central (chegam ao nosso controle de mídia) → Spotify =====

    private static void Botao(Keycode tecla)
    {
        try
        {
            foreach (var acao in new[] { KeyEventActions.Down, KeyEventActions.Up })
            {
                var i = new Intent(Intent.ActionMediaButton);
                i.SetPackage(Spotify);
                i.PutExtra(Intent.ExtraKeyEvent, new KeyEvent(acao, tecla));
                Ctx.SendBroadcast(i);
            }
        }
        catch (Exception ex)
        {
            Log.Warn(Tag, $"Botão para o Spotify: {ex.Message}");
        }
    }

    private sealed class Retorno : MediaSession.Callback
    {
        // O nosso controle fica sempre "tocando": tocar e pausar viram a mesma tecla de alternar no Spotify
        public override void OnPlay() => Botao(Keycode.MediaPlayPause);

        public override void OnPause() => Botao(Keycode.MediaPlayPause);

        public override void OnSkipToNext() => Botao(Keycode.MediaNext);

        public override void OnSkipToPrevious() => Botao(Keycode.MediaPrevious);

        public override void OnStop() => Botao(Keycode.MediaStop);
    }
}
