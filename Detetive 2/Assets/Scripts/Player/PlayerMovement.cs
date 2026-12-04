using TMPro;
using UnityEngine;
using UnityEngine.Rendering.VirtualTexturing;
using static Unity.Burst.Intrinsics.X86;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movimento")]
    public float velocidade = 0f;

    [Tooltip("Velocidade que o jogador terá quando a investigação for liberada.")]
    public float velocidadeAposInvestigacao = 3f;

    [Header("Gravidade")]
    public float gravidade = -9.81f;
    public float velocidadeQueda = -2f;

    [Header("Pulo")]
    public float forcaPulo = 5f;

    [Header("Mouse")]
    public float sensibilidadeMouse = 100f;
    public Transform cameraTransform;

    private CharacterController controller;

    public Animator animator;
    public TMP_InputField campoTexto;

    bool mouseTravado = true;

    [Header("Bloqueio de movimento")]
    public bool movimentoBloqueado = false;

    private PcInteragir ultimoPC;

    [Header("UI de interação")]
    public PromptInteracaoUI promptInteracao;

    public bool usandoComputador = false;
    private ComputadorInteract computadorEmUso;

    float rotacaoX = 0f;
    float velocidadeY = 0f;

    [Header("Som de Passos")]
    public AudioSource audioPassos;

    [Tooltip("Som de passos. Pode ser um áudio em loop.")]
    public AudioClip somPassos;

    [Range(0f, 1f)]
    public float volumePassos = 0.65f;

    private const float DURACAO_TRANSICAO_PASSOS = 0.12f;
    private bool pararPassosAposTransicao;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        PrepararFonteDePassos();
    }

    void Update()
    {
        if (usandoComputador)
        {
            PararPassos();
            AtualizarVolumePassos();

            if (Input.GetKeyDown(KeyCode.E))
            {
                if (computadorEmUso != null)
                    computadorEmUso.SairComputador(this);
            }

            return;
        }

        if (!mouseTravado)
        {
            PararPassos();
            AtualizarVolumePassos();

            if (Input.GetKeyDown(KeyCode.V))
            {
                mouseTravado = true;

                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            return;
        }

        float mouseX =
            Input.GetAxis("Mouse X") *
            sensibilidadeMouse *
            Time.deltaTime;

        float mouseY =
            Input.GetAxis("Mouse Y") *
            sensibilidadeMouse *
            Time.deltaTime;

        rotacaoX -= mouseY;

        rotacaoX =
            Mathf.Clamp(
                rotacaoX,
                -90f,
                90f
            );

        cameraTransform.localRotation =
            Quaternion.Euler(
                rotacaoX,
                0f,
                0f
            );

        transform.Rotate(
            Vector3.up * mouseX
        );

        if (!movimentoBloqueado)
        {
            float horizontal =
                Input.GetAxisRaw("Horizontal");

            float vertical =
                Input.GetAxisRaw("Vertical");

            Vector3 movimento =
                transform.right * horizontal +
                transform.forward * vertical;

            movimento =
                movimento.normalized *
                velocidade;

            if (controller.isGrounded)
            {
                if (velocidadeY < 0)
                    velocidadeY = velocidadeQueda;

                if (Input.GetKeyDown(KeyCode.Space))
                {
                    velocidadeY = forcaPulo;
                }
            }
            else
            {
                velocidadeY +=
                    gravidade *
                    Time.deltaTime;
            }

            movimento.y = velocidadeY;

            controller.Move(
                movimento *
                Time.deltaTime
            );

            bool andando =
                horizontal != 0 ||
                vertical != 0;

            if (animator != null)
            {
                animator.SetBool(
                    "isWalking",
                    andando
                );
            }
            Vector3 velocidadeHorizontal = new Vector3(controller.velocity.x, 0f, controller.velocity.z);
            bool jogadorSeMoveNoChao = controller.isGrounded && velocidadeHorizontal.sqrMagnitude > 0.04f;

            if (jogadorSeMoveNoChao)
            {
                TocarPassos();
            }
            else
            {
                PararPassos();
            }

            AtualizarVolumePassos();

            Ray ray =
                new Ray(
                    cameraTransform.position,
                    cameraTransform.forward
                );

            RaycastHit hit;

            if (
                Physics.Raycast(
                    ray,
                    out hit,
                    Mathf.Infinity
                )
            )
            {
                PcInteragir pc =
                    hit.collider.GetComponentInParent<PcInteragir>();

                if (pc != null)
                {
                    if (ultimoPC != pc)
                    {
                        if (ultimoPC != null)
                            ultimoPC.RemoverDestaque();

                        pc.Destacar();

                        ultimoPC = pc;

                        if (promptInteracao != null)
                            promptInteracao.Mostrar();
                    }

                    if (Input.GetKeyDown(KeyCode.E))
                    {
                        Debug.Log(
                            "Tecla E pressionada, objeto acertado: " +
                            hit.collider.gameObject.name
                        );

                        ComputadorInteract comp =
                            hit.collider.GetComponentInParent<ComputadorInteract>();

                        if (comp != null)
                        {
                            Debug.Log(
                                "ComputadorInteract encontrado em: " +
                                comp.gameObject.name
                            );

                            computadorEmUso = comp;

                            comp.UsarComputador(this);

                            if (promptInteracao != null)
                                promptInteracao.Esconder();
                        }
                        else
                        {
                            Debug.LogWarning(
                                "Nenhum ComputadorInteract encontrado no objeto ou nos pais de: " +
                                hit.collider.gameObject.name
                            );
                        }
                    }
                }
                else
                {
                    if (ultimoPC != null)
                    {
                        ultimoPC.RemoverDestaque();

                        ultimoPC = null;

                        if (promptInteracao != null)
                            promptInteracao.Esconder();
                    }
                }
            }
            else
            {
                if (ultimoPC != null)
                {
                    ultimoPC.RemoverDestaque();

                    ultimoPC = null;

                    if (promptInteracao != null)
                        promptInteracao.Esconder();
                }
            }

        }
        else
        {
            PararPassos();
            if (animator != null)
                animator.SetBool("isWalking", false);
            AtualizarVolumePassos();
        }

        if (Input.GetKeyDown(KeyCode.V))
        {
            mouseTravado = !mouseTravado;

            if (mouseTravado)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                if (campoTexto != null)
                {
                    campoTexto.ActivateInputField();
                    campoTexto.Select();
                }
            }
        }
    }

    public void DefinirMovimentoBloqueado(bool bloquear)
    {
        movimentoBloqueado = bloquear;

        if (bloquear)
        {
            PararPassos();

            if (animator != null)
                animator.SetBool("isWalking", false);
        }
    }

    void TocarPassos()
    {
        if (audioPassos == null || somPassos == null)
            return;

        pararPassosAposTransicao = false;

        if (!audioPassos.isPlaying)
        {
            audioPassos.volume = 0f;
            audioPassos.Play();
        }
    }

    void PararPassos()
    {
        if (audioPassos != null && audioPassos.isPlaying)
            pararPassosAposTransicao = true;
    }

    private void AtualizarVolumePassos()
    {
        if (audioPassos == null)
            return;

        if (!audioPassos.isPlaying)
        {
            audioPassos.volume = volumePassos;
            pararPassosAposTransicao = false;
            return;
        }

        float volumeAlvo = pararPassosAposTransicao ? 0f : volumePassos;
        float velocidadeFade = Mathf.Max(volumePassos, 0.05f) / DURACAO_TRANSICAO_PASSOS;
        audioPassos.volume = Mathf.MoveTowards(
            audioPassos.volume,
            volumeAlvo,
            velocidadeFade * Time.unscaledDeltaTime);

        if (pararPassosAposTransicao && audioPassos.volume <= 0.001f)
        {
            audioPassos.Stop();
            audioPassos.volume = volumePassos;
            pararPassosAposTransicao = false;
        }
    }

    private void PrepararFonteDePassos()
    {
        if (audioPassos != null && FonteCompartilhadaComBotoes(audioPassos))
            audioPassos.Stop();

        if (audioPassos == null || FonteCompartilhadaComBotoes(audioPassos))
        {
            Transform objetoPassos = transform.Find("Audio Passos");
            bool criarFonte = objetoPassos == null;

            if (objetoPassos == null)
            {
                GameObject novoObjeto = new GameObject("Audio Passos");
                objetoPassos = novoObjeto.transform;
                objetoPassos.SetParent(transform, false);
            }

            audioPassos = objetoPassos.GetComponent<AudioSource>();
            if (audioPassos == null)
            {
                audioPassos = objetoPassos.gameObject.AddComponent<AudioSource>();
                criarFonte = true;
            }

            if (criarFonte)
                audioPassos.spatialBlend = 1f;
        }

        audioPassos.Stop();
        audioPassos.clip = somPassos;
        audioPassos.volume = volumePassos;
        audioPassos.loop = true;
        audioPassos.playOnAwake = false;
        AudioManager.ColocarFonteEmEfeitos(audioPassos);
    }

    private static bool FonteCompartilhadaComBotoes(AudioSource fonte)
    {
        if (fonte == null)
            return false;

        string nomeObjeto = fonte.gameObject.name.ToLowerInvariant();
        string nomeClipe = fonte.clip != null ? fonte.clip.name.ToLowerInvariant() : string.Empty;
        if (nomeObjeto.Contains("efeitos") || nomeClipe.Contains("botão") ||
            nomeClipe.Contains("botao") || nomeClipe.Contains("button") ||
            nomeClipe.Contains("click") || nomeClipe.Contains("clique"))
        {
            return true;
        }

        MenuButtonEffect[] botoes = FindObjectsByType<MenuButtonEffect>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        foreach (MenuButtonEffect botao in botoes)
        {
            if (botao != null && botao.FonteDeAudio == fonte)
                return true;
        }

        return false;
    }
}
