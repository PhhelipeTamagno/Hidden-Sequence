using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    [Header("Menus")]
    public GameObject pauseMenu;
    public GameObject configPanel;

    [Header("Volume")]
    public Slider volumeSlider;
    public Slider effectsSlider;

    [Header("Cena do Menu Principal")]
    public string menuSceneName = "Menu";

    private bool isPaused;

    private void Start()
    {
        if (pauseMenu != null)
            pauseMenu.SetActive(false);

        if (configPanel != null)
            configPanel.SetActive(false);

        EncontrarSlidersSeNecessario();
        AplicarConfiguracaoDeAudio();
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (!isPaused)
        {
            Pause();
            return;
        }

        if (configPanel != null && configPanel.activeSelf)
            CloseConfig();
        else
            Resume();
    }

    public void Pause()
    {
        if (pauseMenu != null)
            pauseMenu.SetActive(true);

        Time.timeScale = 0f;
        isPaused = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Resume()
    {
        if (pauseMenu != null)
            pauseMenu.SetActive(false);

        if (configPanel != null)
            configPanel.SetActive(false);

        Time.timeScale = 1f;
        isPaused = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OpenConfig()
    {
        if (configPanel != null)
            configPanel.SetActive(true);

        AtualizarControlesDeVolume();
    }

    public void CloseConfig()
    {
        if (configPanel != null)
            configPanel.SetActive(false);
    }

    public void ChangeVolume(float volume)
    {
        AudioManager.DefinirVolumeGeral(volume);
    }

    public void ChangeEffectsVolume(float volume)
    {
        AudioManager.DefinirVolumeEfeitos(volume);
    }

    public void ExitToMenu()
    {
        Time.timeScale = 1f;
        isPaused = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(menuSceneName);
    }

    private void EncontrarSlidersSeNecessario()
    {
        if (pauseMenu == null && configPanel == null)
            return;

        GameObject raiz = pauseMenu != null ? pauseMenu : configPanel;
        Slider[] sliders = raiz.GetComponentsInChildren<Slider>(true);

        if (volumeSlider == null)
            volumeSlider = EncontrarSlider(sliders, "geral", "Geral");

        if (effectsSlider == null)
            effectsSlider = EncontrarSlider(sliders, "Efeitos", "Efeito");
    }

    private static Slider EncontrarSlider(Slider[] sliders, params string[] nomes)
    {
        foreach (Slider slider in sliders)
        {
            foreach (string nome in nomes)
            {
                if (string.Equals(slider.gameObject.name, nome, StringComparison.OrdinalIgnoreCase))
                    return slider;
            }
        }

        return null;
    }

    private void AplicarConfiguracaoDeAudio()
    {
        float volumeGeral = AudioManager.VolumeGeral;
        float volumeEfeitos = AudioManager.VolumeEfeitos;

        AudioManager.DefinirVolumeGeral(volumeGeral);
        AudioManager.DefinirVolumeEfeitos(volumeEfeitos);

        ConfigurarSliderLegado(volumeSlider, volumeGeral);
        ConfigurarSliderLegado(effectsSlider, volumeEfeitos);
        AtualizarControlesDeVolume();
    }

    private void AtualizarControlesDeVolume()
    {
        if (pauseMenu != null)
            VolumeButtonControl.AtualizarDentro(pauseMenu.transform);

        if (configPanel != null && configPanel != pauseMenu)
            VolumeButtonControl.AtualizarDentro(configPanel.transform);
    }

    private static void ConfigurarSliderLegado(Slider slider, float valor)
    {
        if (slider == null)
            return;

        slider.SetValueWithoutNotify(valor);
    }
}
