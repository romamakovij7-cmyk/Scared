using UnityEngine;
using UnityEngine.SceneManagement; // Обов'язково для роботи зі сценами!

public class UISceneSwitcher : MonoBehaviour
{
  

    // Цей метод ми підключимо до UI Кнопки
    public void LoadNextScene()
    {
        
            SceneManager.LoadScene("Game");
     
    }
}