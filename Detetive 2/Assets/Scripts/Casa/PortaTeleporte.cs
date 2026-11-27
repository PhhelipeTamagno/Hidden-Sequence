using UnityEngine;
using System.Collections;

public class TeleportDoor : MonoBehaviour
{
    [Header("Destino do teletransporte")]
    public Transform destino;

    private GameObject jogador;
    private bool jogadorPerto = false;
    private bool teleportando = false;

    private void OnTriggerEnter(Collider other)
    {
        VerificarJogador(other);
    }

    private void OnTriggerStay(Collider other)
    {
        VerificarJogador(other);
    }

    private void OnTriggerExit(Collider other)
    {
        GameObject playerEncontrado = EncontrarJogador(other);

        if (playerEncontrado != null && playerEncontrado == jogador)
        {
            jogadorPerto = false;
            jogador = null;
        }
    }

    private void VerificarJogador(Collider other)
    {
        GameObject playerEncontrado = EncontrarJogador(other);

        if (playerEncontrado != null)
        {
            jogador = playerEncontrado;
            jogadorPerto = true;
        }
    }

    private GameObject EncontrarJogador(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            return other.gameObject;
        }

        Transform pai = other.transform.parent;

        while (pai != null)
        {
            if (pai.CompareTag("Player"))
            {
                return pai.gameObject;
            }

            pai = pai.parent;
        }

        return null;
    }

    private void Update()
    {
        if (!jogadorPerto || teleportando || jogador == null)
            return;

        // Verifica se o jogador está usando o computador
        PlayerMovement movimento = jogador.GetComponent<PlayerMovement>();

        if (movimento != null && movimento.usandoComputador)
            return;

        // A tecla E funciona independentemente do estado do cursor
        if (Input.GetKeyDown(KeyCode.E))
        {
            Teletransportar();
        }
    }

    private void Teletransportar()
    {
        if (destino == null || jogador == null)
        {
            Debug.LogWarning("Destino ou jogador não configurado!");
            return;
        }

        StartCoroutine(TeletransporteCoroutine());
    }

    private IEnumerator TeletransporteCoroutine()
    {
        teleportando = true;

        CharacterController controller =
            jogador.GetComponent<CharacterController>();

        if (controller != null)
        {
            controller.enabled = false;
        }

        jogador.transform.position = destino.position;
        jogador.transform.rotation = destino.rotation;

        if (controller != null)
        {
            controller.enabled = true;
        }

        jogadorPerto = false;

        // Evita ativação imediata novamente
        yield return new WaitForSeconds(0.5f);

        teleportando = false;
    }
}