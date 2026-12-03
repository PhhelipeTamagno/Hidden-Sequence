
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using EasyTransition;

public class CenaDerrotaController : MonoBehaviour
{
    [Header("Animacao do suspeito")]
    public Animator animatorSuspeito;
    public string triggerSaida = "Sair";
    public float tempoAnimacaoSaida = 4f;

    [Header("Mensagem de derrota")]
    public GameObject painelDerrota;
    public TMP_Text textoDerrota;
    public string mensagemDerrota = "DERROTA";
    public float tempoMensagem = 3f;

    [Header("Transicao")]
    public Transition transition;
    public float delayTransicao = 1f;

    [Header("Retorno para investigacao")]
    public string nomeCenaInvestigacao = "CenaInvestigacao";

    private void Start()
    {
        if (painelDerrota != null)
            painelDerrota.SetActive(false);

        StartCoroutine(ExecutarCenaDerrota());
    }

    private IEnumerator ExecutarCenaDerrota()
    {
       
        if (animatorSuspeito != null)
            animatorSuspeito.SetTrigger(triggerSaida);

        yield return new WaitForSeconds(tempoAnimacaoSaida);

        
        if (painelDerrota != null)
            painelDerrota.SetActive(true);

        if (textoDerrota != null)
            textoDerrota.text = mensagemDerrota;

        yield return new WaitForSeconds(tempoMensagem);

        
        if (transition != null)
        {
            transition.gameObject.SetActive(true);

            yield return new WaitForSeconds(delayTransicao);
        }

    
        SceneManager.LoadScene(nomeCenaInvestigacao);
    }
}
