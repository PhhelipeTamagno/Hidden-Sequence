
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.SceneManagement;
using EasyTransition;

public class ItensEncontrados : MonoBehaviour
{
    [System.Serializable]
    public class Item
    {
        public string nome;

        [Header("Imagem da Hotbar")]
        public Image imagem;

        [Header("Cor quando encontrado")]
        public Color corEncontrado = Color.white;

        [Header("Cor antes de encontrar")]
        public Color corNaoEncontrado = Color.black;

        [HideInInspector]
        public bool encontrado = false;
    }

    [Header("Itens que precisam ser encontrados")]
    public Item garrafa;
    public Item faca;
    public Item digital;

    [Header("Sons de Coleta")]
    public AudioSource audioSource;
    public AudioClip somGarrafa;
    public AudioClip somFaca;

    private float tempoFinalDosSons = 0f;

    [Header("Elementos do Canvas para esconder")]
    public GameObject[] elementosParaEsconder;

    [Header("Texto Final")]
    public TMP_Text textoFinal;

    [Header("Fala do Policial")]
    public GameObject painelFala;
    public TMP_Text textoFala;

    [TextArea(2, 4)]
    public string falaPolicial =
        "EU ACHEI TUDO QUE EU PRECISO, AGORA TENHO PROVAS PARA USAR NO INTERROGATÓRIO E VER SE É ELE MESMO.";

    [SerializeField] private float velocidadeDigitacao = 0.04f;
    [SerializeField] private float tempoAposFala = 1.5f;

    [Header("Cena para carregar")]
    public string nomeDaCena;

    [Header("Easy Transition")]
    [SerializeField] private Transition transition;
    [SerializeField] private float delay = 1f;

    private bool todasEncontradas = false;
    private bool transicaoIniciada = false;

    private void Start()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        AtualizarItem(garrafa);
        AtualizarItem(faca);
        AtualizarItem(digital);

        if (textoFinal != null)
            textoFinal.gameObject.SetActive(false);

        if (painelFala != null)
            painelFala.SetActive(false);
    }

    private void Update()
    {
        if (transicaoIniciada)
            return;

        GarantirImagemVisivel(garrafa);
        GarantirImagemVisivel(faca);
        GarantirImagemVisivel(digital);

        VerificarTodasEncontradas();
    }

    // =========================
    // IMAGENS
    // =========================

    private void GarantirImagemVisivel(Item item)
    {
        if (item == null || item.imagem == null)
            return;

        item.imagem.enabled = true;

        Color cor = item.imagem.color;
        cor.a = 1f;
        item.imagem.color = cor;
    }

    // =========================
    // GARRAFA
    // =========================

    public void EncontrarGarrafa()
    {
        if (garrafa == null || garrafa.encontrado || transicaoIniciada)
            return;

        garrafa.encontrado = true;

        AtualizarItem(garrafa);

        TocarSom(somGarrafa);

        Debug.Log("GARRAFA COLETADA!");
    }

    // =========================
    // FACA
    // =========================

    public void EncontrarFaca()
    {
        if (faca == null || faca.encontrado || transicaoIniciada)
            return;

        faca.encontrado = true;

        AtualizarItem(faca);

        TocarSom(somFaca);

        Debug.Log("FACA COLETADA!");
    }

    // =========================
    // REPRODUZIR SOM
    // =========================

    private void TocarSom(AudioClip som)
    {
        if (audioSource == null)
        {
            Debug.LogError("AudioSource não configurado!");
            return;
        }

        if (som == null)
        {
            Debug.LogError("Som de coleta não configurado!");
            return;
        }

        audioSource.PlayOneShot(som);

        float fimDoSom = Time.time + som.length;

        if (fimDoSom > tempoFinalDosSons)
            tempoFinalDosSons = fimDoSom;
    }

    // =========================
    // DIGITAL
    // =========================

    public void EncontrarDigital()
    {
        if (digital == null || digital.encontrado || transicaoIniciada)
            return;

        digital.encontrado = true;

        AtualizarItem(digital);

        Debug.Log("DIGITAL LIBERADA NA HOTBAR!");
    }

    public void DigitalMirada()
    {
        if (digital == null || digital.imagem == null)
            return;

        if (!digital.encontrado)
            EncontrarDigital();
    }

    public void DigitalNaoMirada()
    {
        if (digital == null || digital.imagem == null)
            return;

        if (!digital.encontrado)
        {
            digital.imagem.enabled = true;

            Color cor = digital.corNaoEncontrado;
            cor.a = 1f;

            digital.imagem.color = cor;
        }
    }

    // =========================
    // VERIFICAR ITENS
    // =========================

    private void VerificarTodasEncontradas()
    {
        if (todasEncontradas)
            return;

        if (garrafa != null &&
            faca != null &&
            digital != null &&
            garrafa.encontrado &&
            faca.encontrado &&
            digital.encontrado)
        {
            todasEncontradas = true;

            StartCoroutine(TransicaoECarregarCena());
        }
    }

    // =========================
    // TRANSIÇÃO
    // =========================

    private IEnumerator TransicaoECarregarCena()
    {
        if (transicaoIniciada)
            yield break;

        transicaoIniciada = true;

        // Aguarda todos os sons de coleta terminarem
        while (Time.time < tempoFinalDosSons)
        {
            yield return null;
        }

        // Pequena margem para garantir o término
        yield return new WaitForSeconds(0.2f);

        if (elementosParaEsconder != null)
        {
            foreach (GameObject elemento in elementosParaEsconder)
            {
                if (elemento != null)
                    elemento.SetActive(false);
            }
        }

        if (textoFinal != null)
        {
            textoFinal.gameObject.SetActive(true);

            textoFinal.text =
                "Depois que você encontrou as pistas, você voltou para a delegacia para terminar o caso.";
        }

        yield return new WaitForSeconds(1f);

        if (textoFinal != null)
            textoFinal.gameObject.SetActive(false);

        if (painelFala != null)
            painelFala.SetActive(true);

        if (painelFala != null && textoFala != null)
        {
            yield return StartCoroutine(DigitarFala(falaPolicial));

            yield return new WaitForSeconds(tempoAposFala);
        }

        if (string.IsNullOrEmpty(nomeDaCena))
        {
            Debug.LogError(
                "ItensEncontrados: Nome da cena não foi definido!"
            );

            yield break;
        }

        if (transition != null)
        {
            transition.gameObject.SetActive(true);
        }
        else
        {
            Debug.LogWarning(
                "ItensEncontrados: Transition não foi colocado no Inspector!"
            );
        }

        yield return new WaitForSeconds(delay);

        SceneManager.LoadScene(nomeDaCena);
    }

    // =========================
    // TEXTO DIGITADO
    // =========================

    private IEnumerator DigitarFala(string fala)
    {
        textoFala.text = "";

        foreach (char letra in fala)
        {
            textoFala.text += letra;

            yield return new WaitForSeconds(velocidadeDigitacao);
        }
    }

    // =========================
    // ATUALIZAR ITEM
    // =========================

    private void AtualizarItem(Item item)
    {
        if (item == null || item.imagem == null)
            return;

        item.imagem.enabled = true;

        Color cor = item.encontrado
            ? item.corEncontrado
            : item.corNaoEncontrado;

        cor.a = 1f;

        item.imagem.color = cor;
    }

    // =========================
    // CONSULTAR ITENS
    // =========================

    public bool GarrafaFoiEncontrada()
    {
        return garrafa != null && garrafa.encontrado;
    }

    public bool FacaFoiEncontrada()
    {
        return faca != null && faca.encontrado;
    }

    public bool DigitalFoiEncontrada()
    {
        return digital != null && digital.encontrado;
    }
}
