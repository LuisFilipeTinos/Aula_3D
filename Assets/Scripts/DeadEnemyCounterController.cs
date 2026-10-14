using TMPro;
using UnityEngine;

public class DeadEnemyCounterController : MonoBehaviour
{
    [SerializeField] PlayerController player;
    [SerializeField] TextMeshProUGUI enemyText;

    void OnEnable() => player.OnEnemiesChanged += Atualizar;
    void OnDisable() => player.OnEnemiesChanged -= Atualizar;

    void Atualizar(int total)
    {
        enemyText.text = "Inimigos abatidos: " + total.ToString();
    }
}
