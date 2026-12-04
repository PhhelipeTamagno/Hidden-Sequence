using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody))]
public class CarroSistema : MonoBehaviour
{
    [Header("========== MOVIMENTO ==========")]

    public float velocidadeMaxima = 25f;
    public float velocidadeRe = 8f;
    public float forcaMotor = 9000f;

    [Header("========== FRENAGEM ==========")]

    public float forcaFreio = 15000f;
    public float desaceleracao = 2.5f;

    [Header("========== DIREÇÃO ==========")]

    public float anguloMaximo = 32f;
    public float distanciaEixos = 2.6f;
    public float velocidadeVolante = 5f;
    public float perdaVelocidadeCurva = 0.8f;

    [Header("========== ADERÊNCIA ==========")]

    public float aderencia = 10f;

    [Header("========== SENSORES ==========")]

    public SensorDirecaoCarro sensorFrente;
    public SensorDirecaoCarro sensorTras;
    public SensorDirecaoCarro sensorEsquerda;
    public SensorDirecaoCarro sensorDireita;

    [Header("========== PLAYER ==========")]

    public GameObject player;
    public Transform pontoEntrada;
    public Transform pontoSaida;
    public float distanciaEntrada = 3f;

    [Header("========== CÂMERA ==========")]

    public Camera cameraCarro;
    public float sensibilidadeMouseX = 0.1f;
    public float sensibilidadeMouseY = 0.07f;
    public float limiteHorizontal = 180f;
    public float limiteBaixo = 20f;
    public float limiteCima = 60f;
    public bool inverterMouseY = false;
    public bool esconderCursor = true;

    [Header("========== RODAS DIANTEIRAS ==========")]

    public Transform rodaFrenteEsquerda;
    public Transform rodaFrenteDireita;
    public float anguloMaximoRodas = 32f;
    public float velocidadeRodas = 8f;

    [Header("========== ÁUDIO ==========")]

    public AudioSource somMotor;
    public AudioSource somPorta;
    public AudioClip somPortaAbrindo;
    public AudioClip somPortaFechando;

    [Header("========== BUZINA (H) ==========")]

    public AudioSource somBuzina;
    public AudioClip clipeBuzina;

    [Header("========== SIRENE (T) ==========")]

    public AudioSource somSirene;
    public AudioClip clipeSirene;
    public GameObject[] luzesSirene;

    private bool sireneLigada = false;

    [Header("========== SOM DO MOTOR ==========")]

    public float pitchMinimo = 0.7f;
    public float pitchMaximo = 1.8f;

    [Range(0f, 1f)]
    public float volumeMotor = 1f;

    [Header("========== ORIENTAÇÃO ==========")]

    public bool frenteNoEixoX = true;

    private Rigidbody rb;

    private bool jogadorDentro = false;
    private bool colisaoParouCarro = false;
    private int direcaoEscapeColisao = 0;

    private float aceleracao = 0f;
    private float direcao = 0f;
    private float direcaoSuave = 0f;


    private Canvas velocimetroCanvas;
    private TextMeshProUGUI velocimetroTexto;


    void Start()
    {
        rb = GetComponent<Rigidbody>();

        CriarVelocimetro();

        rb.interpolation =
            RigidbodyInterpolation.Interpolate;

        rb.collisionDetectionMode =
            CollisionDetectionMode.ContinuousDynamic;

        rb.constraints =
            RigidbodyConstraints.FreezeRotationX |
            RigidbodyConstraints.FreezeRotationZ;

        if (cameraCarro != null)
        {
            cameraCarro.enabled = false;
        }

        if (somMotor != null)
        {
            somMotor.loop = true;
            somMotor.playOnAwake = false;
            somMotor.volume = volumeMotor;
        }

        if (somBuzina != null)
        {
            somBuzina.clip = clipeBuzina;
            somBuzina.loop = true;
            somBuzina.playOnAwake = false;
        }

        if (somSirene != null)
        {
            somSirene.clip = clipeSirene;
            somSirene.loop = true;
            somSirene.playOnAwake = false;
        }

        DefinirLuzesSirene(false);

        if (esconderCursor)
        {
            Cursor.lockState =
                CursorLockMode.None;

            Cursor.visible = true;
        }
    }

    void Update()
    {
        AtualizarVelocimetro();

        if (!jogadorDentro || Keyboard.current == null)
        {
            AtualizarSomMotor();
            return;
        }

        LerControles();
        LerBuzinaESirene();
        AtualizarSomMotor();
    }

    void FixedUpdate()
    {
        if (!jogadorDentro)
            return;

        AplicarMotor();

        LimitarVelocidadeLongitudinal();

        AplicarAderencia();

        AplicarDirecao();

        AtualizarRodasDianteiras();
    }

    Vector3 GetDirecaoFrente()
    {
        if (frenteNoEixoX)
            return transform.right;

        return transform.forward;
    }

    Vector3 GetDirecaoFrenteHorizontal()
    {
        Vector3 frente =
            GetDirecaoFrente();

        frente.y = 0f;

        return frente.normalized;
    }

    public void EntrarPorInteracao(GameObject jogador)
    {
        if (jogadorDentro)
            return;

        if (jogador != null)
            player = jogador;

        jogadorDentro = true;
        colisaoParouCarro = false;
        direcaoEscapeColisao = 0;
        aceleracao = 0f;
        direcao = 0f;
        direcaoSuave = 0f;

        if (cameraCarro != null)
            cameraCarro.enabled = true;

        if (somPorta != null && somPortaFechando != null)
            somPorta.PlayOneShot(somPortaFechando);

        if (somMotor != null)
            somMotor.Play();
    }

    public void SairPorInteracao()
    {
        if (!jogadorDentro)
            return;

        jogadorDentro = false;
        aceleracao = 0f;
        direcao = 0f;
        direcaoSuave = 0f;
        colisaoParouCarro = false;
        direcaoEscapeColisao = 0;

        if (rb != null)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            rb.angularVelocity = Vector3.zero;
        }

        if (cameraCarro != null)
            cameraCarro.enabled = false;

        if (somPorta != null && somPortaAbrindo != null)
            somPorta.PlayOneShot(somPortaAbrindo);

        if (somMotor != null)
            somMotor.Stop();

        if (somBuzina != null && somBuzina.isPlaying)
            somBuzina.Stop();

        if (somSirene != null && somSirene.isPlaying)
            somSirene.Stop();

        sireneLigada = false;
        DefinirLuzesSirene(false);
    }

    void LerControles()
    {
        aceleracao = 0f;
        direcao = 0f;

        bool w =
            Keyboard.current.wKey.isPressed;

        bool s =
            Keyboard.current.sKey.isPressed;

        bool a =
            Keyboard.current.aKey.isPressed;

        bool d =
            Keyboard.current.dKey.isPressed;

        if (colisaoParouCarro)
        {
            bool controlesSoltos = !w && !s && !a && !d;
            bool tentandoRecuar = direcaoEscapeColisao < 0 && s && !TrasBloqueado();
            bool tentandoAvancar = direcaoEscapeColisao > 0 && w && !FrenteBloqueada();
            bool colisaoSemDirecao = direcaoEscapeColisao == 0 &&
                ((s && !TrasBloqueado()) || (w && !FrenteBloqueada()));

            if (controlesSoltos || tentandoRecuar || tentandoAvancar || colisaoSemDirecao)
            {
                colisaoParouCarro = false;
                direcaoEscapeColisao = 0;
            }
            else
            {
                return;
            }
        }

        if (w &&
            !FrenteBloqueada())
        {
            aceleracao = 1f;
        }

        if (s &&
            !TrasBloqueado())
        {
            aceleracao = -1f;
        }

        if (a &&
            !EsquerdaBloqueada())
        {
            direcao = -1f;
        }

        if (d &&
            !DireitaBloqueada())
        {
            direcao = 1f;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (rb == null || collision == null || collision.contactCount == 0)
        {
            return;
        }

        bool bateuEmUmaSuperficieVertical = false;

        foreach (ContactPoint contato in collision.contacts)
        {
            if (Mathf.Abs(Vector3.Dot(contato.normal, Vector3.up)) < 0.65f)
            {
                bateuEmUmaSuperficieVertical = true;
                break;
            }
        }

        if (!bateuEmUmaSuperficieVertical)
        {
            return;
        }

        float velocidadeAntesDaColisao = Vector3.Dot(rb.linearVelocity, GetDirecaoFrenteHorizontal());
        direcaoEscapeColisao = velocidadeAntesDaColisao > 0.1f ? -1 : velocidadeAntesDaColisao < -0.1f ? 1 : 0;

        Vector3 velocidade = rb.linearVelocity;
        rb.linearVelocity = new Vector3(0f, velocidade.y, 0f);
        rb.angularVelocity = Vector3.zero;
        aceleracao = 0f;
        direcao = 0f;
        direcaoSuave = 0f;
        colisaoParouCarro = true;
    }

    bool FrenteBloqueada()
    {
        if (sensorFrente == null)
            return false;

        return sensorFrente.Bloqueado;
    }

    bool TrasBloqueado()
    {
        if (sensorTras == null)
            return false;

        return sensorTras.Bloqueado;
    }

    bool EsquerdaBloqueada()
    {
        if (sensorEsquerda == null)
            return false;

        return sensorEsquerda.Bloqueado;
    }

    bool DireitaBloqueada()
    {
        if (sensorDireita == null)
            return false;

        return sensorDireita.Bloqueado;
    }

    void LerBuzinaESirene()
    {
        if (somBuzina != null &&
            clipeBuzina != null)
        {
            if (Keyboard.current.hKey.wasPressedThisFrame)
            {
                somBuzina.Play();
            }

            if (Keyboard.current.hKey.wasReleasedThisFrame)
            {
                somBuzina.Stop();
            }
        }

        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            sireneLigada =
                !sireneLigada;

            if (somSirene != null &&
                clipeSirene != null)
            {
                if (sireneLigada)
                {
                    somSirene.Play();
                }
                else
                {
                    somSirene.Stop();
                }
            }

            DefinirLuzesSirene(
                sireneLigada
            );
        }
    }

    void DefinirLuzesSirene(bool ligado)
    {
        if (luzesSirene == null)
            return;

        foreach (GameObject luz in luzesSirene)
        {
            if (luz != null)
            {
                luz.SetActive(ligado);
            }
        }
    }

    void AplicarMotor()
    {
        Vector3 frente =
            GetDirecaoFrente();

        float velocidadeFrente =
            Vector3.Dot(
                rb.linearVelocity,
                frente
            );

        if (aceleracao > 0f)
        {
            if (FrenteBloqueada())
            {
                if (velocidadeFrente > 0f)
                {
                    Vector3 velocidade =
                        rb.linearVelocity;

                    velocidade -=
                        frente *
                        velocidadeFrente;

                    rb.linearVelocity =
                        new Vector3(
                            velocidade.x,
                            rb.linearVelocity.y,
                            velocidade.z
                        );
                }

                return;
            }

            if (velocidadeFrente <
                velocidadeMaxima)
            {
                rb.AddForce(
                    frente *
                    forcaMotor,
                    ForceMode.Force
                );
            }

            return;
        }

        if (aceleracao < 0f)
        {
            if (TrasBloqueado())
            {
                if (velocidadeFrente < 0f)
                {
                    Vector3 velocidade =
                        rb.linearVelocity;

                    velocidade -=
                        frente *
                        velocidadeFrente;

                    rb.linearVelocity =
                        new Vector3(
                            velocidade.x,
                            rb.linearVelocity.y,
                            velocidade.z
                        );
                }

                return;
            }

            if (velocidadeFrente > 0.5f)
            {
                rb.AddForce(
                    -frente *
                    forcaFreio,
                    ForceMode.Force
                );
            }
            else
            {
                float velocidadeReAtual =
                    Vector3.Dot(
                        rb.linearVelocity,
                        -frente
                    );

                if (velocidadeReAtual <
                    velocidadeRe)
                {
                    rb.AddForce(
                        -frente *
                        (forcaMotor * 1f),
                        ForceMode.Force
                    );
                }
            }

            return;
        }

        Vector3 vel =
            rb.linearVelocity;

        Vector3 horizontal =
            new Vector3(
                vel.x,
                0f,
                vel.z
            );

        horizontal =
            Vector3.MoveTowards(
                horizontal,
                Vector3.zero,
                desaceleracao *
                Time.fixedDeltaTime
            );

        rb.linearVelocity =
            new Vector3(
                horizontal.x,
                vel.y,
                horizontal.z
            );
    }

    void LimitarVelocidadeLongitudinal()
    {
        Vector3 frente = GetDirecaoFrenteHorizontal();
        Vector3 velocidade = rb.linearVelocity;
        Vector3 velocidadeHorizontal = new Vector3(velocidade.x, 0f, velocidade.z);
        float velocidadeFrente = Vector3.Dot(velocidadeHorizontal, frente);

        float limiteFrente = Mathf.Max(0f, velocidadeMaxima);
        float limiteTras = Mathf.Max(0f, velocidadeRe);

        if (velocidadeFrente > limiteFrente)
        {
            velocidadeHorizontal -= frente * (velocidadeFrente - limiteFrente);
        }
        else if (velocidadeFrente < -limiteTras)
        {
            velocidadeHorizontal -= frente * (velocidadeFrente + limiteTras);
        }

        rb.linearVelocity = new Vector3(
            velocidadeHorizontal.x,
            velocidade.y,
            velocidadeHorizontal.z
        );
    }

    void CriarVelocimetro()
    {
        GameObject canvasObject = new GameObject(
            "Velocimetro do carro",
            typeof(Canvas),
            typeof(CanvasScaler)
        );

        velocimetroCanvas = canvasObject.GetComponent<Canvas>();
        velocimetroCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        velocimetroCanvas.sortingOrder = 100;

        CanvasGroup canvasGroup = canvasObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject painelObject = new GameObject(
            "Painel do velocimetro",
            typeof(RectTransform),
            typeof(Image)
        );
        painelObject.transform.SetParent(canvasObject.transform, false);

        RectTransform painelRect = painelObject.GetComponent<RectTransform>();
        painelRect.anchorMin = new Vector2(1f, 0f);
        painelRect.anchorMax = new Vector2(1f, 0f);
        painelRect.pivot = new Vector2(1f, 0f);
        painelRect.anchoredPosition = new Vector2(-36f, 36f);
        painelRect.sizeDelta = new Vector2(230f, 112f);

        Image painelImagem = painelObject.GetComponent<Image>();
        painelImagem.color = new Color(0.035f, 0.055f, 0.075f, 0.88f);
        painelImagem.raycastTarget = false;

        GameObject textoObject = new GameObject(
            "Leitura da velocidade",
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );
        textoObject.transform.SetParent(painelObject.transform, false);

        RectTransform textoRect = textoObject.GetComponent<RectTransform>();
        textoRect.anchorMin = Vector2.zero;
        textoRect.anchorMax = Vector2.one;
        textoRect.offsetMin = new Vector2(8f, 5f);
        textoRect.offsetMax = new Vector2(-8f, -5f);

        velocimetroTexto = textoObject.GetComponent<TextMeshProUGUI>();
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

        velocimetroCanvas.enabled = true;
    }

    void AtualizarVelocimetro()
    {
        if (velocimetroCanvas == null || rb == null)
            return;

        CanvasGroup canvasGroup = velocimetroCanvas.GetComponent<CanvasGroup>();
        if (canvasGroup != null)
        {
            canvasGroup.alpha = jogadorDentro ? 1f : 0f;
        }

        if (!jogadorDentro || velocimetroTexto == null)
            return;

        Vector3 velocidadeHorizontal =
            Vector3.ProjectOnPlane(rb.linearVelocity, Vector3.up);

        float velocidadeKmh =
            Mathf.Abs(Vector3.Dot(velocidadeHorizontal, GetDirecaoFrenteHorizontal())) * 3.6f;
        int velocidadeExibida = Mathf.RoundToInt(velocidadeKmh);

        velocimetroTexto.text =
            "<size=18>VELOCIDADE</size>\n<size=48>" +
            velocidadeExibida.ToString("000") +
            "</size> <size=17>km/h</size>";
    }

    void AplicarAderencia()
    {
        Vector3 frente =
            GetDirecaoFrenteHorizontal();

        Vector3 lado =
            Vector3.Cross(
                Vector3.up,
                frente
            );

        Vector3 vel =
            rb.linearVelocity;

        Vector3 horizontal =
            new Vector3(
                vel.x,
                0f,
                vel.z
            );

        float vFrente =
            Vector3.Dot(
                horizontal,
                frente
            );

        float vLado =
            Vector3.Dot(
                horizontal,
                lado
            );

        float t =
            1f -
            Mathf.Exp(
                -aderencia *
                Time.fixedDeltaTime
            );

        vLado =
            Mathf.Lerp(
                vLado,
                0f,
                t
            );

        Vector3 nova =
            frente *
            vFrente +
            lado *
            vLado;

        rb.linearVelocity =
            new Vector3(
                nova.x,
                vel.y,
                nova.z
            );
    }

    void AplicarDirecao()
    {
        direcaoSuave =
            Mathf.MoveTowards(
                direcaoSuave,
                direcao,
                velocidadeVolante *
                Time.fixedDeltaTime
            );

        rb.angularVelocity =
            Vector3.zero;

        Vector3 frente =
            GetDirecaoFrenteHorizontal();

        float velocidadeFrente =
            Vector3.Dot(
                rb.linearVelocity,
                frente
            );

        if (Mathf.Abs(
            velocidadeFrente
        ) < 0.1f)
        {
            return;
        }

        if (direcaoSuave < 0f &&
            EsquerdaBloqueada())
        {
            direcaoSuave = 0f;
        }

        if (direcaoSuave > 0f &&
            DireitaBloqueada())
        {
            direcaoSuave = 0f;
        }

        float percentual =
            Mathf.Clamp01(
                Mathf.Abs(
                    velocidadeFrente
                ) /
                velocidadeMaxima
            );

        float fator =
            Mathf.Lerp(
                1f,
                0.35f,
                percentual
            );

        float anguloRad =
            direcaoSuave *
            anguloMaximo *
            fator *
            Mathf.Deg2Rad;

        float giro =
            velocidadeFrente *
            Mathf.Tan(anguloRad) /
            distanciaEixos;

        float graus =
            giro *
            Mathf.Rad2Deg *
            Time.fixedDeltaTime;

        rb.MoveRotation(
            rb.rotation *
            Quaternion.Euler(
                0f,
                graus,
                0f
            )
        );

        Vector3 vel =
            rb.linearVelocity;

        Vector3 horizontal =
            new Vector3(
                vel.x,
                0f,
                vel.z
            );

        float perda =
            Mathf.Abs(
                direcaoSuave
            ) *
            perdaVelocidadeCurva *
            Time.fixedDeltaTime;

        horizontal =
            Vector3.MoveTowards(
                horizontal,
                Vector3.zero,
                perda
            );

        rb.linearVelocity =
            new Vector3(
                horizontal.x,
                vel.y,
                horizontal.z
            );
    }

    void AtualizarRodasDianteiras()
    {
        if (rodaFrenteEsquerda == null ||
            rodaFrenteDireita == null)
        {
            return;
        }

        float percentual =
            Mathf.Clamp01(
                rb.linearVelocity.magnitude /
                velocidadeMaxima
            );

        float fator =
            Mathf.Lerp(
                1f,
                0.35f,
                percentual
            );

        float angulo =
            direcaoSuave *
            anguloMaximoRodas *
            fator;

        Quaternion rotacaoRodas =
            Quaternion.Euler(
                0f,
                angulo,
                0f
            );

        rodaFrenteEsquerda.localRotation =
            Quaternion.Slerp(
                rodaFrenteEsquerda.localRotation,
                rotacaoRodas,
                velocidadeRodas *
                Time.fixedDeltaTime
            );

        rodaFrenteDireita.localRotation =
            Quaternion.Slerp(
                rodaFrenteDireita.localRotation,
                rotacaoRodas,
                velocidadeRodas *
                Time.fixedDeltaTime
            );
    }

    void AtualizarSomMotor()
    {
        if (!jogadorDentro)
            return;

        if (somMotor == null)
            return;

        float velocidade =
            rb.linearVelocity.magnitude;

        float velocidadeNormalizada =
            Mathf.Clamp01(
                velocidade /
                velocidadeMaxima
            );

        somMotor.pitch =
            Mathf.Lerp(
                pitchMinimo,
                pitchMaximo,
                velocidadeNormalizada
            );

        somMotor.volume =
            volumeMotor;
    }

    void OnDrawGizmosSelected()
    {
        if (pontoEntrada != null)
        {
            Gizmos.color =
                Color.green;

            Gizmos.DrawSphere(
                pontoEntrada.position,
                0.3f
            );

            Gizmos.DrawWireSphere(
                pontoEntrada.position,
                distanciaEntrada
            );
        }

        if (pontoSaida != null)
        {
            Gizmos.color =
                Color.red;

            Gizmos.DrawSphere(
                pontoSaida.position,
                0.3f
            );
        }

        Vector3 frente;

        if (frenteNoEixoX)
        {
            frente =
                transform.right;
        }
        else
        {
            frente =
                transform.forward;
        }

        Gizmos.color =
            Color.blue;

        Gizmos.DrawLine(
            transform.position,
            transform.position +
            frente * 3f
        );
    }
}
