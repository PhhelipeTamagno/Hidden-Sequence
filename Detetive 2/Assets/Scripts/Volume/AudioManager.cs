using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Mixer")]
    public AudioMixer audioMixer;

    [Header("Sliders do menu principal")]
    public Slider sliderMaster;
    public Slider sliderEfeitos;

    private const string MASTER_KEY = "VolumeMaster";
    private const string EFEITOS_KEY = "VolumeEfeitos";
    private const string LEGACY_MASTER_KEY = "Volume";
    private const string MASTER_PARAMETER = "MasterVolume";
    private const string EFEITOS_PARAMETER = "EfeitosVolume";
    private const string AUDIO_MIXER_RESOURCE = "DetetiveAudio";
    private const float MIN_DB = -80f;
    private const float SOURCE_SCAN_INTERVAL = 0.5f;

    private static AudioMixer mixerDoBootstrap;
    private AudioMixerGroup grupoGeral;
    private AudioMixerGroup grupoEfeitos;
    private AudioSource audioSourceBotoes;
    private float proximaBuscaDeFontes;

    public static AudioSource FonteDeAudioParaBotoes =>
        Instance != null ? Instance.audioSourceBotoes : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CriarGerenciadorAntesDaCena()
    {
        if (Instance != null)
            return;

        mixerDoBootstrap = Resources.Load<AudioMixer>(AUDIO_MIXER_RESOURCE);

        GameObject objetoAudio = new GameObject("AudioManager");
        objetoAudio.AddComponent<AudioManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Instance.ReceberSlidersDoMenu(sliderMaster, sliderEfeitos);
            Destroy(this);
            return;
        }

        Instance = this;

        if (audioMixer == null)
            audioMixer = mixerDoBootstrap;

        if (audioMixer == null)
            audioMixer = Resources.Load<AudioMixer>(AUDIO_MIXER_RESOURCE);

        audioSourceBotoes = GetComponent<AudioSource>();
        if (audioSourceBotoes == null)
            audioSourceBotoes = gameObject.AddComponent<AudioSource>();

        audioSourceBotoes.playOnAwake = false;
        audioSourceBotoes.loop = false;
        audioSourceBotoes.spatialBlend = 0f;

        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += AoCarregarCena;

        if (audioMixer == null)
            Debug.LogError("O AudioMixer DetetiveAudio não foi encontrado em Resources.");

        AplicarVolumesSalvos();
    }

    private void Start()
    {
        if (Instance != this)
            return;

        ConfigurarSlidersDoMenu();
        AtualizarRotasDeAudio();
    }

    private void Update()
    {
        if (Instance != this || Time.unscaledTime < proximaBuscaDeFontes)
            return;

        proximaBuscaDeFontes = Time.unscaledTime + SOURCE_SCAN_INTERVAL;
        AtualizarRotasDeAudio();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= AoCarregarCena;

        if (Instance == this)
            Instance = null;
    }

    private void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        if (Instance != this)
            return;

        ConfigurarSlidersDoMenu();
        AtualizarRotasDeAudio();
    }

    private void ReceberSlidersDoMenu(Slider sliderGeral, Slider sliderDeEfeitos)
    {
        if (sliderGeral != null)
            sliderMaster = sliderGeral;

        if (sliderDeEfeitos != null)
            sliderEfeitos = sliderDeEfeitos;

        ConfigurarSlidersDoMenu();
    }

    private void ConfigurarSlidersDoMenu()
    {
        ConfigurarSliderLegado(sliderMaster, VolumeGeral);
        ConfigurarSliderLegado(sliderEfeitos, VolumeEfeitos);
        VolumeButtonControl.AtualizarTodos();
    }

    private static void ConfigurarSliderLegado(Slider slider, float valor)
    {
        if (slider == null)
            return;

        slider.SetValueWithoutNotify(valor);
    }

    public void AlterarMaster(float valor)
    {
        DefinirVolumeGeral(valor);
    }

    public void AlterarEfeitos(float valor)
    {
        DefinirVolumeEfeitos(valor);
    }

    public static float VolumeGeral
    {
        get
        {
            if (PlayerPrefs.HasKey(MASTER_KEY))
                return Mathf.Clamp01(PlayerPrefs.GetFloat(MASTER_KEY, 1f));

            return Mathf.Clamp01(PlayerPrefs.GetFloat(LEGACY_MASTER_KEY, 1f));
        }
    }

    public static float VolumeEfeitos => Mathf.Clamp01(PlayerPrefs.GetFloat(EFEITOS_KEY, 1f));

    public static void DefinirVolumeGeral(float valor)
    {
        valor = Mathf.Clamp01(valor);
        PlayerPrefs.SetFloat(MASTER_KEY, valor);
        PlayerPrefs.SetFloat(LEGACY_MASTER_KEY, valor);
        PlayerPrefs.Save();

        bool aplicadoNoMixer = Instance != null && Instance.AplicarVolumeNoMixer(MASTER_PARAMETER, valor);
        AudioListener.volume = aplicadoNoMixer ? 1f : valor;
        VolumeButtonControl.AtualizarTodos();
    }

    public static void DefinirVolumeEfeitos(float valor)
    {
        valor = Mathf.Clamp01(valor);
        PlayerPrefs.SetFloat(EFEITOS_KEY, valor);
        PlayerPrefs.Save();

        if (Instance != null && !Instance.AplicarVolumeNoMixer(EFEITOS_PARAMETER, valor))
            Debug.LogWarning("Não foi possível aplicar o volume de efeitos no AudioMixer.");

        VolumeButtonControl.AtualizarTodos();
    }

    public static void ColocarFonteEmEfeitos(AudioSource fonte)
    {
        if (fonte == null || Instance == null || Instance.audioMixer == null)
            return;

        if (Instance.grupoEfeitos == null)
            Instance.grupoEfeitos = Instance.EncontrarGrupo("Efeitos");

        if (Instance.grupoEfeitos != null)
            fonte.outputAudioMixerGroup = Instance.grupoEfeitos;
    }

    private void AplicarVolumesSalvos()
    {
        bool masterAplicado = AplicarVolumeNoMixer(MASTER_PARAMETER, VolumeGeral);
        AplicarVolumeNoMixer(EFEITOS_PARAMETER, VolumeEfeitos);
        AudioListener.volume = masterAplicado ? 1f : VolumeGeral;
    }

    private bool AplicarVolumeNoMixer(string parametro, float valor)
    {
        if (audioMixer == null)
            return false;

        return audioMixer.SetFloat(parametro, VolumeParaDecibeis(valor));
    }

    private static float VolumeParaDecibeis(float valor)
    {
        return valor <= 0.0001f ? MIN_DB : Mathf.Log10(valor) * 20f;
    }

    private void AtualizarRotasDeAudio()
    {
        if (audioMixer == null)
            return;

        grupoGeral = EncontrarGrupo("Master");
        grupoEfeitos = EncontrarGrupo("Efeitos");

        if (grupoGeral == null)
            return;

        HashSet<AudioSource> fontesDeEfeitos = EncontrarFontesDePassosEBotoes();
        AudioSource[] fontes = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (AudioSource fonte in fontes)
        {
            if (fonte == null)
                continue;

            bool deveUsarEfeitos = !EhMusica(fonte) &&
                                   (fontesDeEfeitos.Contains(fonte) || NomeIndicaPassosOuBotao(fonte));
            AudioMixerGroup grupo = deveUsarEfeitos && grupoEfeitos != null
                ? grupoEfeitos
                : grupoGeral;

            if (fonte.outputAudioMixerGroup != grupo)
                fonte.outputAudioMixerGroup = grupo;
        }
    }

    private static HashSet<AudioSource> EncontrarFontesDePassosEBotoes()
    {
        HashSet<AudioSource> fontes = new HashSet<AudioSource>();

        PlayerMovement[] jogadores = FindObjectsByType<PlayerMovement>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        foreach (PlayerMovement jogador in jogadores)
        {
            if (jogador != null && jogador.audioPassos != null)
                fontes.Add(jogador.audioPassos);
        }

        MenuButtonEffect[] botoes = FindObjectsByType<MenuButtonEffect>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        foreach (MenuButtonEffect botao in botoes)
        {
            if (botao != null && botao.FonteDeAudio != null)
                fontes.Add(botao.FonteDeAudio);
        }

        return fontes;
    }

    private static bool NomeIndicaPassosOuBotao(AudioSource fonte)
    {
        string nomeObjeto = fonte.gameObject.name.ToLowerInvariant();
        string nomeClipe = fonte.clip != null ? fonte.clip.name.ToLowerInvariant() : string.Empty;
        string identificacao = nomeObjeto + " " + nomeClipe;

        return identificacao.Contains("passo") ||
               identificacao.Contains("andar") ||
               identificacao.Contains("footstep") ||
               identificacao.Contains("step") ||
               identificacao.Contains("botao") ||
               identificacao.Contains("botão") ||
               identificacao.Contains("botões") ||
               identificacao.Contains("button") ||
               identificacao.Contains("click") ||
               identificacao.Contains("clique");
    }

    private static bool EhMusica(AudioSource fonte)
    {
        MusicaAnimacaoCreditos musicaCreditos = fonte.GetComponentInParent<MusicaAnimacaoCreditos>();
        if (musicaCreditos != null && (musicaCreditos.audioSource == fonte || musicaCreditos.audioSource == null))
            return true;

        string nomeObjeto = fonte.gameObject.name.ToLowerInvariant();
        string nomeClipe = fonte.clip != null ? fonte.clip.name.ToLowerInvariant() : string.Empty;
        string identificacao = nomeObjeto + " " + nomeClipe;

        return identificacao.Contains("music") ||
               identificacao.Contains("música") ||
               identificacao.Contains("musica") ||
               identificacao.Contains("trilha") ||
               identificacao.Contains("suspense") ||
               identificacao.Contains("ambient") ||
               identificacao.Contains("ambiente") ||
               identificacao.Contains("bgm") ||
               identificacao.Contains("fundo") ||
               identificacao.Contains("background") ||
               identificacao.Contains("soundtrack") ||
               identificacao.Contains("tema");
    }

    private AudioMixerGroup EncontrarGrupo(string nome)
    {
        string caminho = nome == "Master" ? "Master" : "Master/" + nome;
        AudioMixerGroup[] grupos = audioMixer.FindMatchingGroups(caminho);

        if (grupos != null && grupos.Length > 0)
            return grupos[0];

        grupos = audioMixer.FindMatchingGroups(nome);
        return grupos != null && grupos.Length > 0 ? grupos[0] : null;
    }

}
