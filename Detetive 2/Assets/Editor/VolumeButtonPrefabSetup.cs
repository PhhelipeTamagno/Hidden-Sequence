using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.IO;

public static class VolumeButtonPrefabSetup
{
    [MenuItem("Tools/Detetive 2/Atualizar controles de volume nos prefabs")]
    public static void Aplicar()
    {
        ConverterPrefab("Assets/prefabio/Pause.prefab", new[] { "geral", "Efeitos" }, new[] { false, true });
        ConverterPrefab("Assets/prefabio/Configuração.prefab", new[] { "Master", "Efeitos" }, new[] { false, true });
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Controles de volume atualizados nos prefabs Pause e Configuração.");
    }

    private static void ConverterPrefab(string caminho, string[] nomes, bool[] canaisDeEfeitos)
    {
        GameObject raiz = PrefabUtility.LoadPrefabContents(caminho);
        try
        {
            for (int i = 0; i < nomes.Length; i++)
            {
                Transform alvo = EncontrarComponente(raiz.transform, nomes[i]);
                if (alvo == null)
                {
                    Debug.LogError("Não encontrei o controle '" + nomes[i] + "' em " + caminho);
                    continue;
                }

                VolumeButtonControl controle = alvo.GetComponent<VolumeButtonControl>();
                if (controle != null)
                    continue;

                Slider slider = alvo.GetComponent<Slider>();
                if (slider != null)
                    slider.enabled = false;

                OcultarVisualAntigo(alvo);
                Button menos = CriarBotao(alvo, "Diminuir volume", "−", -54f);
                TMP_Text valor = CriarPorcentagem(alvo);
                Button mais = CriarBotao(alvo, "Aumentar volume", "+", 54f);

                controle = alvo.gameObject.AddComponent<VolumeButtonControl>();
                controle.Inicializar(canaisDeEfeitos[i], menos, mais, valor);
            }

            PrefabUtility.SaveAsPrefabAsset(raiz, caminho);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(raiz);
        }
    }

    private static Transform EncontrarComponente(Transform raiz, string nome)
    {
        foreach (Transform filho in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (filho.name == nome && filho.GetComponent<Slider>() != null)
                return filho;
        }
        return null;
    }

    private static void OcultarVisualAntigo(Transform alvo)
    {
        string[] nomesVisuais = { "Background", "Fill Area", "Handle Slide Area" };
        foreach (Transform filho in alvo)
        {
            foreach (string nome in nomesVisuais)
            {
                if (filho.name == nome)
                {
                    filho.gameObject.SetActive(false);
                    break;
                }
            }
        }
    }

    private static Button CriarBotao(Transform pai, string nome, string texto, float x)
    {
        GameObject objeto = new GameObject(nome, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        objeto.layer = pai.gameObject.layer;
        objeto.transform.SetParent(pai, false);

        RectTransform rect = (RectTransform)objeto.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, 0f);
        rect.sizeDelta = new Vector2(36f, 28f);

        Image imagem = objeto.GetComponent<Image>();
        imagem.color = new Color(0.12f, 0.42f, 0.48f, 1f);
        Button botao = objeto.GetComponent<Button>();
        botao.targetGraphic = imagem;
        botao.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock cores = botao.colors;
        cores.normalColor = Color.white;
        cores.highlightedColor = new Color(0.78f, 0.96f, 0.96f, 1f);
        cores.pressedColor = new Color(0.56f, 0.84f, 0.86f, 1f);
        cores.selectedColor = cores.highlightedColor;
        botao.colors = cores;

        TMP_Text rotulo = CriarTexto(objeto.transform, "Símbolo", texto, 28f, FontStyles.Bold);
        RectTransform textoRect = (RectTransform)rotulo.transform;
        textoRect.anchorMin = Vector2.zero;
        textoRect.anchorMax = Vector2.one;
        textoRect.offsetMin = Vector2.zero;
        textoRect.offsetMax = Vector2.zero;
        rotulo.raycastTarget = false;
        return botao;
    }

    private static TMP_Text CriarPorcentagem(Transform pai)
    {
        TMP_Text texto = CriarTexto(pai, "Porcentagem do volume", "100%", 24f, FontStyles.Bold);
        RectTransform rect = (RectTransform)texto.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(64f, 28f);
        texto.raycastTarget = false;
        return texto;
    }

    private static TMP_Text CriarTexto(Transform pai, string nome, string texto, float tamanho, FontStyles estilo)
    {
        GameObject objeto = new GameObject(nome, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        objeto.layer = pai.gameObject.layer;
        objeto.transform.SetParent(pai, false);
        TMP_Text componente = objeto.GetComponent<TextMeshProUGUI>();
        componente.text = texto;
        componente.font = TMP_Settings.defaultFontAsset;
        componente.fontSize = tamanho;
        componente.fontStyle = estilo;
        componente.color = Color.white;
        componente.alignment = TextAlignmentOptions.Center;
        componente.margin = Vector4.zero;
        componente.textWrappingMode = TextWrappingModes.NoWrap;
        return componente;
    }
}
