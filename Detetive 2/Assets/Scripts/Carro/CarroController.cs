using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody))]
public class CarroController : MonoBehaviour
{
    [Header("Movimento")]
    public float velocidade = 10f;
    public float velocidadeRe = 5f;
    public float velocidadeRotacao = 50f;

    [Header("Frenagem")]
    public float desaceleracao = 2.5f;
    public float forcaFreio = 8f;

    [Header("Sons do Carro")]
    public AudioSource audioSource;
    public AudioClip somEntrar;
    public AudioClip somSair;

    private Rigidbody rb;
    private bool controleViaCarroSistema;
    private float vertical;
    private float horizontal;
    private float velocidadeAtual = 0f;
    private bool colisaoParouCarro;

    private GameObject velocimetroObjeto;
    private CanvasGroup velocimetroCanvasGroup;
    private TextMeshProUGUI velocimetroTexto;

    void Awake()
    {
        CarroSistema sistema = GetComponent<CarroSistema>();
        controleViaCarroSistema = sistema != null && sistema.enabled;
        rb = GetComponent<Rigidbody>();

        rb.constraints =
            RigidbodyConstraints.FreezeRotationX |
            RigidbodyConstraints.FreezeRotationZ;

        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        if (!controleViaCarroSistema)
            CriarVelocimetro();
    }

    void OnEnable()
    {
        if (velocimetroCanvasGroup != null)
            velocimetroCanvasGroup.alpha = 0f;
    }

    void OnDisable()
    {
        if (velocimetroCanvasGroup != null)
            velocimetroCanvasGroup.alpha = 0f;

        if (controleViaCarroSistema)
            return;

        vertical = 0f;
        horizontal = 0f;
        velocidadeAtual = 0f;
        colisaoParouCarro = false;
        ZerarMovimentoHorizontal();
    }

    void Update()
    {
        if (controleViaCarroSistema)
            return;

        vertical = Input.GetAxisRaw("Vertical");
        horizontal = Input.GetAxisRaw("Horizontal");

        // Depois de uma batida, exige que o jogador solte os controles antes de voltar a acelerar.
        if (colisaoParouCarro &&
            Mathf.Abs(vertical) < 0.01f &&
            Mathf.Abs(horizontal) < 0.01f)
        {
            colisaoParouCarro = false;
        }

        AtualizarVelocimetro();
    }

    void FixedUpdate()
    {
        if (controleViaCarroSistema || !enabled || rb == null)
            return;

        if (colisaoParouCarro)
        {
            ZerarMovimentoHorizontal();
            return;
        }

        if (vertical > 0f)
        {
            velocidadeAtual = Mathf.MoveTowards(
                velocidadeAtual,
                velocidade,
                desaceleracao * Time.fixedDeltaTime
            );
        }
        else if (vertical < 0f)
        {
            if (velocidadeAtual > 0f)
            {
                velocidadeAtual = Mathf.MoveTowards(
                    velocidadeAtual,
                    0f,
                    forcaFreio * Time.fixedDeltaTime
                );
            }
            else
            {
                velocidadeAtual = Mathf.MoveTowards(
                    velocidadeAtual,
                    -velocidadeRe,
                    desaceleracao * Time.fixedDeltaTime
                );
            }
        }
        else
        {
            velocidadeAtual = Mathf.MoveTowards(
                velocidadeAtual,
                0f,
                desaceleracao * Time.fixedDeltaTime
            );
        }

        Vector3 movimento = transform.forward * velocidadeAtual;
        rb.MovePosition(rb.position + movimento * Time.fixedDeltaTime);

        float fatorGiro = Mathf.Clamp01(Mathf.Abs(velocidadeAtual) / Mathf.Max(velocidade, 0.01f));
        float direcaoGiro = velocidadeAtual >= 0f ? 1f : -1f;
        float anguloGiro = horizontal * velocidadeRotacao * fatorGiro * direcaoGiro * Time.fixedDeltaTime;

        rb.MoveRotation(
            rb.rotation * Quaternion.Euler(0f, anguloGiro, 0f)
        );
    }

    void OnCollisionEnter(Collision colisao)
    {
        if (controleViaCarroSistema)
            return;

        if (rb == null || colisao == null || colisao.rigidbody == rb)
            return;

        for (int i = 0; i < colisao.contactCount; i++)
        {
            ContactPoint contato = colisao.GetContact(i);
            float alinhamentoComChao = Mathf.Abs(Vector3.Dot(contato.normal, Vector3.up));

            if (alinhamentoComChao < 0.65f)
            {
                PararPorColisao();
                return;
            }
        }
    }

    void PararPorColisao()
    {
        colisaoParouCarro = true;
        velocidadeAtual = 0f;
        ZerarMovimentoHorizontal();
    }

    void ZerarMovimentoHorizontal()
    {
        if (rb == null)
            return;

        Vector3 velocidadeCorpo = rb.linearVelocity;
        rb.linearVelocity = new Vector3(0f, velocidadeCorpo.y, 0f);
        rb.angularVelocity = Vector3.zero;
    }

    void CriarVelocimetro()
    {
        if (velocimetroObjeto != null)
            return;

        velocimetroObjeto = new GameObject(
            "Velocimetro do CarroPlayer",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(CanvasGroup)
        );

        Canvas canvas = velocimetroObjeto.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = velocimetroObjeto.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        velocimetroCanvasGroup = velocimetroObjeto.GetComponent<CanvasGroup>();
        velocimetroCanvasGroup.alpha = 0f;
        velocimetroCanvasGroup.interactable = false;
        velocimetroCanvasGroup.blocksRaycasts = false;

        GameObject painelObjeto = new GameObject(
            "Painel do Velocimetro",
            typeof(RectTransform),
            typeof(Image)
        );
        painelObjeto.transform.SetParent(velocimetroObjeto.transform, false);

        RectTransform painelRect = painelObjeto.GetComponent<RectTransform>();
        painelRect.anchorMin = new Vector2(1f, 0f);
        painelRect.anchorMax = new Vector2(1f, 0f);
        painelRect.pivot = new Vector2(1f, 0f);
        painelRect.anchoredPosition = new Vector2(-32f, 32f);
        painelRect.sizeDelta = new Vector2(250f, 108f);

        Image painelImagem = painelObjeto.GetComponent<Image>();
        painelImagem.color = new Color(0.035f, 0.055f, 0.08f, 0.88f);
        painelImagem.raycastTarget = false;

        GameObject textoObjeto = new GameObject(
            "Leitura da Velocidade",
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );
        textoObjeto.transform.SetParent(painelObjeto.transform, false);

        RectTransform textoRect = textoObjeto.GetComponent<RectTransform>();
        textoRect.anchorMin = Vector2.zero;
        textoRect.anchorMax = Vector2.one;
        textoRect.offsetMin = new Vector2(8f, 4f);
        textoRect.offsetMax = new Vector2(-8f, -4f);

        velocimetroTexto = textoObjeto.GetComponent<TextMeshProUGUI>();
        velocimetroTexto.font = TMP_Settings.defaultFontAsset;
        if (velocimetroTexto.font == null)
        {
            velocimetroTexto.font = Resources.Load<TMP_FontAsset>(
                "Fonts & Materials/LiberationSans SDF"
            );
        }

        velocimetroTexto.alignment = TextAlignmentOptions.Center;
        velocimetroTexto.fontSize = 22f;
        velocimetroTexto.color = Color.white;
        velocimetroTexto.richText = true;
        velocimetroTexto.textWrappingMode = TextWrappingModes.NoWrap;
        velocimetroTexto.raycastTarget = false;
        velocimetroTexto.text = "<size=18>VELOCIDADE</size>\n<size=48>000</size> <size=17>km/h</size>";
    }

    void AtualizarVelocimetro()
    {
        if (velocimetroCanvasGroup == null || velocimetroTexto == null)
            return;

        velocimetroCanvasGroup.alpha = enabled ? 1f : 0f;

        float velocidadeKmh = Mathf.Abs(velocidadeAtual) * 3.6f;
        int velocidadeExibida = Mathf.RoundToInt(velocidadeKmh);
        velocimetroTexto.text =
            "<size=18>VELOCIDADE</size>\n<size=48>" +
            velocidadeExibida.ToString("000") +
            "</size> <size=17>km/h</size>";
    }

    // Chamar quando o jogador entrar no carro
    public void TocarSomEntrar()
    {
        if (audioSource != null && somEntrar != null)
            audioSource.PlayOneShot(somEntrar);
    }

    // Chamar quando o jogador sair do carro
    public void TocarSomSair()
    {
        if (audioSource != null && somSair != null)
            audioSource.PlayOneShot(somSair);
    }
}
