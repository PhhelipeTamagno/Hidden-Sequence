using UnityEngine;

public class CarroInteragir : MonoBehaviour
{
    [Header("Visual de Destaque")]
    public Renderer[] renderers;
    public Color corBrilho = Color.yellow;

    [Range(0f, 5f)]
    public float intensidadeBrilho = 1.5f;


    [Header("Direção")]
    public CarroController carroController;


    [Header("Câmera")]
    public Camera cameraCarro;


    [Header("UI")]
    public GameObject mira;


    [Header("Indicador de Destino")]
    public IndicadorDestino indicadorDestino;


    [Header("Popup Cena do Crime")]
    public CenaDoCrimeIntro cenaDoCrimeIntro;


    [Header("Câmera do Carro")]
    public float sensibilidadeMouse = 3f;
    public float distanciaCamera = 6f;
    public float alturaCamera = 2f;
    public float anguloMinimoVertical = -20f;
    public float anguloMaximoVertical = 60f;


    private float rotacaoHorizontal;
    private float rotacaoVertical = 20f;


    private MaterialPropertyBlock propertyBlock;
    private bool destacado = false;


    private GameObject playerAtual;
    private PlayerMovement playerMovementAtual;
    private PlayerInteracao playerInteracaoAtual;

    private Camera cameraPlayerAtual;
    private AudioListener audioListenerPlayerAtual;
    private AudioListener audioListenerCarro;
    private Collider[] collidersPlayerAtual;
    private bool[] collidersPlayerAtivosAntes;
    private bool cameraPlayerAtivaAntes;
    private bool audioListenerPlayerAtivoAntes;

    private bool playerDentro = false;
    private CarroSistema carroSistema;


    private CursorLockMode cursorLockAnterior;
    private bool cursorVisivelAnterior;


    // Impede sair do carro no mesmo frame em que entrou
    private int frameDeEntrada = -1;


    void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();


        if (renderers == null ||
            renderers.Length == 0 ||
            ContemNulos(renderers))
        {
            renderers = GetComponentsInChildren<Renderer>();
        }


        carroSistema = GetComponent<CarroSistema>();
        DefinirControleCarro(false);


        if (cameraCarro != null)
        {
            cameraCarro.enabled = false;
            audioListenerCarro = cameraCarro.GetComponent<AudioListener>();
            if (audioListenerCarro != null)
                audioListenerCarro.enabled = false;
        }


        // Indicador começa desligado
        if (indicadorDestino != null)
            indicadorDestino.mostrarIndicador = false;
    }


    void DefinirControleCarro(bool ativo)
    {
        if (carroController == null)
            return;

        if (carroSistema != null && carroSistema.enabled)
        {
            // CarroSistema controla o carro; mantem este componente ativo sem criar um segundo controle.
            carroController.enabled = true;
            return;
        }

        carroController.enabled = ativo;
    }

    bool ContemNulos(Renderer[] array)
    {
        foreach (var r in array)
        {
            if (r == null)
                return true;
        }

        return false;
    }


    // =========================================================
    // DESTAQUE
    // =========================================================

    public void Destacar()
    {
        if (destacado)
            return;


        destacado = true;


        foreach (var rend in renderers)
        {
            if (rend == null)
                continue;


            rend.GetPropertyBlock(propertyBlock);


            propertyBlock.SetColor(
                "_EmissionColor",
                corBrilho * intensidadeBrilho
            );


            rend.SetPropertyBlock(propertyBlock);
        }
    }


    public void RemoverDestaque()
    {
        if (!destacado)
            return;


        destacado = false;


        foreach (var rend in renderers)
        {
            if (rend == null)
                continue;


            rend.GetPropertyBlock(propertyBlock);


            propertyBlock.SetColor(
                "_EmissionColor",
                Color.black
            );


            rend.SetPropertyBlock(propertyBlock);
        }
    }


    // =========================================================
    // ENTRAR NO CARRO
    // =========================================================

    public void EntrarCarro(GameObject player)
    {
        if (playerDentro)
            return;


        playerDentro = true;


        // Impede que o mesmo E seja usado para sair
        frameDeEntrada = Time.frameCount;


        playerAtual = player;


        playerMovementAtual =
            player.GetComponent<PlayerMovement>();


        playerInteracaoAtual =
            player.GetComponent<PlayerInteracao>();

        if (carroSistema != null)
            carroSistema.EntrarPorInteracao(player);

        DesativarColisoresPlayer();


        RemoverDestaque();


        // Desliga movimento do player
        if (playerMovementAtual != null)
            playerMovementAtual.enabled = false;


        // Desliga interação do player
        if (playerInteracaoAtual != null)
            playerInteracaoAtual.enabled = false;


        // Esconde modelo do player
        SetVisibilidadePlayer(false);


        // Pega câmera do player
        cameraPlayerAtual = ObterCameraPlayer();
        if (cameraPlayerAtual != null)
        {
            cameraPlayerAtivaAntes = cameraPlayerAtual.enabled;
            audioListenerPlayerAtual = cameraPlayerAtual.GetComponent<AudioListener>();
            audioListenerPlayerAtivoAntes =
                audioListenerPlayerAtual != null && audioListenerPlayerAtual.enabled;

            cameraPlayerAtual.enabled = false;
            if (audioListenerPlayerAtual != null)
                audioListenerPlayerAtual.enabled = false;
        }

        // Mantém a câmera ativa na hierarquia e alterna apenas os componentes de câmera/áudio.
        if (cameraCarro != null)
        {
            cameraCarro.enabled = true;
            if (audioListenerCarro != null)
                audioListenerCarro.enabled = true;
        }


        // Mantem o controle antigo desligado quando o CarroSistema esta presente.
        DefinirControleCarro(true);


        // =====================================================
        // ATIVA INDICADOR
        // =====================================================

        if (indicadorDestino != null)
        {
            // IMPORTANTE:
            // Agora o indicador acompanha o CARRO,
            // não o player.
            Transform referenciaCarro =
                carroController != null
                ? carroController.transform
                : transform;


            indicadorDestino.DefinirJogador(
                referenciaCarro
            );


            indicadorDestino.mostrarIndicador = true;
        }


        // Esconde mira
        if (mira != null)
            mira.SetActive(false);


        // Câmera começa olhando para frente
        Transform referenciaOrientacaoCamera =
            carroSistema != null
            ? carroSistema.transform
            : carroController != null
                ? carroController.transform
                : transform;

        rotacaoHorizontal =
            referenciaOrientacaoCamera.eulerAngles.y +
            (carroSistema != null && carroSistema.frenteNoEixoX ? 90f : 0f);
        rotacaoVertical = 20f;
        AtualizarCameraCarro();


        // Guarda estado do cursor
        cursorLockAnterior = Cursor.lockState;
        cursorVisivelAnterior = Cursor.visible;


        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;


        // Popup
        if (cenaDoCrimeIntro != null)
            cenaDoCrimeIntro.MostrarPopupCenaDoCrime();


        Debug.Log("Player entrou no carro.");
    }


    // =========================================================
    // UPDATE
    // =========================================================

    void Update()
    {
        if (!playerDentro)
            return;


        // Impede saída no mesmo frame da entrada
        if (Time.frameCount == frameDeEntrada)
            return;


        if (Input.GetKeyDown(KeyCode.E))
        {
            SairCarro();
        }
    }


    // =========================================================
    // SAIR DO CARRO
    // =========================================================

    public void SairCarro()
    {
        if (!playerDentro)
            return;


        playerDentro = false;

        if (carroSistema != null)
            carroSistema.SairPorInteracao();


        // =====================================================
        // PEGA POSIÇÃO ATUAL DO CARRO
        // =====================================================

        Transform carroTransform =
            carroController != null
            ? carroController.transform
            : transform;


        Vector3 posicaoCarro =
            carroTransform.position;


        // Sai pela direita do carro
        Vector3 posicaoSaida =
            posicaoCarro +
            carroTransform.right * 2.5f;


        // Mantém altura do player
        if (playerAtual != null)
        {
            posicaoSaida.y =
                playerAtual.transform.position.y;


            playerAtual.transform.SetPositionAndRotation(
                posicaoSaida,
                Quaternion.LookRotation(-carroTransform.right, Vector3.up)
            );
        }

        RestaurarColisoresPlayer();


        // =====================================================
        // DEVOLVE PLAYER
        // =====================================================

        SetVisibilidadePlayer(true);


        if (playerMovementAtual != null)
            playerMovementAtual.enabled = true;


        if (playerInteracaoAtual != null)
            playerInteracaoAtual.enabled = true;


        // =====================================================
        // CÂMERAS
        // =====================================================

        if (cameraCarro != null)
            cameraCarro.enabled = false;

        if (audioListenerCarro != null)
            audioListenerCarro.enabled = false;

        if (cameraPlayerAtual != null)
            cameraPlayerAtual.enabled = cameraPlayerAtivaAntes;

        if (audioListenerPlayerAtual != null)
            audioListenerPlayerAtual.enabled = audioListenerPlayerAtivoAntes;


        // =====================================================
        // DESLIGA CARRO
        // =====================================================

        DefinirControleCarro(false);


        // =====================================================
        // DESLIGA INDICADOR
        // =====================================================

        if (indicadorDestino != null)
        {
            indicadorDestino.mostrarIndicador = false;
        }


        // =====================================================
        // MIRA
        // =====================================================

        if (mira != null)
            mira.SetActive(true);


        // =====================================================
        // CURSOR
        // =====================================================

        Cursor.lockState = cursorLockAnterior;
        Cursor.visible = cursorVisivelAnterior;


        Debug.Log(
            "Player saiu do carro na posição: " +
            posicaoSaida
        );


        // =====================================================
        // LIMPA REFERÊNCIAS
        // =====================================================

        playerAtual = null;
        playerMovementAtual = null;
        playerInteracaoAtual = null;
        cameraPlayerAtual = null;
        audioListenerPlayerAtual = null;
        collidersPlayerAtual = null;
        collidersPlayerAtivosAntes = null;


        frameDeEntrada = -1;
    }


    // =========================================================
    // VISIBILIDADE DO PLAYER
    // =========================================================

    void SetVisibilidadePlayer(bool visivel)
    {
        if (playerAtual == null)
            return;


        Renderer[] rends =
            playerAtual.GetComponentsInChildren<Renderer>();


        foreach (var rend in rends)
        {
            rend.enabled = visivel;
        }
    }


    Camera ObterCameraPlayer()
    {
        if (playerInteracaoAtual == null)
            return null;

        Transform cameraTransformPlayer = playerInteracaoAtual.cameraTransform;
        if (cameraTransformPlayer != null)
        {
            Camera camera = cameraTransformPlayer.GetComponent<Camera>();
            if (camera == null)
                camera = cameraTransformPlayer.GetComponentInChildren<Camera>(true);

            if (camera != null)
                return camera;
        }

        return playerInteracaoAtual.GetComponentInChildren<Camera>(true);
    }


    void DesativarColisoresPlayer()
    {
        if (playerAtual == null)
            return;

        collidersPlayerAtual = playerAtual.GetComponentsInChildren<Collider>(true);
        collidersPlayerAtivosAntes = new bool[collidersPlayerAtual.Length];

        for (int i = 0; i < collidersPlayerAtual.Length; i++)
        {
            Collider colisor = collidersPlayerAtual[i];
            if (colisor == null)
                continue;

            collidersPlayerAtivosAntes[i] = colisor.enabled;
            colisor.enabled = false;
        }
    }


    void RestaurarColisoresPlayer()
    {
        if (collidersPlayerAtual == null || collidersPlayerAtivosAntes == null)
            return;

        int quantidade = Mathf.Min(
            collidersPlayerAtual.Length,
            collidersPlayerAtivosAntes.Length
        );

        for (int i = 0; i < quantidade; i++)
        {
            if (collidersPlayerAtual[i] != null)
                collidersPlayerAtual[i].enabled = collidersPlayerAtivosAntes[i];
        }

        collidersPlayerAtual = null;
        collidersPlayerAtivosAntes = null;
    }


    // =========================================================
    // CÂMERA
    // =========================================================

    void LateUpdate()
    {
        if (!playerDentro)
            return;


        if (cameraCarro != null)
        {
            AtualizarCameraCarro();
        }
    }


    void AtualizarCameraCarro()
    {
        float mouseX =
            Input.GetAxis("Mouse X") *
            sensibilidadeMouse;


        float mouseY =
            Input.GetAxis("Mouse Y") *
            sensibilidadeMouse;


        rotacaoHorizontal += mouseX;


        rotacaoVertical -= mouseY;


        rotacaoVertical =
            Mathf.Clamp(
                rotacaoVertical,
                anguloMinimoVertical,
                anguloMaximoVertical
            );


        Quaternion rotacao =
            Quaternion.Euler(
                rotacaoVertical,
                rotacaoHorizontal,
                0f
            );


        Vector3 direcaoParaTras =
            rotacao * Vector3.back;


        Transform carroTransform =
            carroController != null
            ? carroController.transform
            : transform;


        Vector3 pontoFoco =
            carroTransform.position +
            Vector3.up * alturaCamera;


        Vector3 posicaoDesejada =
            pontoFoco +
            direcaoParaTras *
            distanciaCamera;


        cameraCarro.transform.position =
            posicaoDesejada;


        cameraCarro.transform.LookAt(
            pontoFoco
        );
    }
}
