using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VolumeButtonControl : MonoBehaviour
{
    [Header("Canal de volume")]
    [SerializeField] private bool efeitos;
    [SerializeField] private Button diminuirButton;
    [SerializeField] private Button aumentarButton;
    [SerializeField] private TMP_Text porcentagemTexto;
    [SerializeField, Range(0.01f, 0.25f)] private float passo = 0.05f;

    private void Awake()
    {
        if (diminuirButton != null)
        {
            diminuirButton.onClick.RemoveListener(Diminuir);
            diminuirButton.onClick.AddListener(Diminuir);
        }

        if (aumentarButton != null)
        {
            aumentarButton.onClick.RemoveListener(Aumentar);
            aumentarButton.onClick.AddListener(Aumentar);
        }

        AtualizarTexto();
    }

    private void OnEnable()
    {
        AtualizarTexto();
    }

    public void Inicializar(bool canalDeEfeitos, Button botaoDiminuir, Button botaoAumentar, TMP_Text texto)
    {
        efeitos = canalDeEfeitos;
        diminuirButton = botaoDiminuir;
        aumentarButton = botaoAumentar;
        porcentagemTexto = texto;
    }

    public void Diminuir()
    {
        DefinirValor(ValorAtual() - passo);
    }

    public void Aumentar()
    {
        DefinirValor(ValorAtual() + passo);
    }

    public void AtualizarTexto()
    {
        if (porcentagemTexto == null)
            return;

        porcentagemTexto.text = Mathf.RoundToInt(ValorAtual() * 100f) + "%";
    }

    private float ValorAtual()
    {
        return efeitos ? AudioManager.VolumeEfeitos : AudioManager.VolumeGeral;
    }

    private void DefinirValor(float valor)
    {
        if (efeitos)
            AudioManager.DefinirVolumeEfeitos(valor);
        else
            AudioManager.DefinirVolumeGeral(valor);

        AtualizarTexto();
    }

    public static void AtualizarTodos()
    {
        VolumeButtonControl[] controles = FindObjectsByType<VolumeButtonControl>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None);

        foreach (VolumeButtonControl controle in controles)
        {
            if (controle != null)
                controle.AtualizarTexto();
        }
    }

    public static void AtualizarDentro(Transform raiz)
    {
        if (raiz == null)
            return;

        VolumeButtonControl[] controles = raiz.GetComponentsInChildren<VolumeButtonControl>(true);
        foreach (VolumeButtonControl controle in controles)
        {
            if (controle != null)
                controle.AtualizarTexto();
        }
    }
}
