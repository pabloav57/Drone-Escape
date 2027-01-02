using System.Collections.Generic;
using UnityEngine;

/// <summary>Recorrido fijo del tutorial: un dron de frente y después una fila de tres.</summary>
internal static class TutorialCourse
{
    private const int LaneCount = 3;
    private const float LaneSpacing = 8f;
    private const float FirstDroneSeconds = 3.6f;
    private const float RowSeconds = 8.6f;

    /// <summary>Posiciones de los drones del recorrido.</summary>
    /// <param name="start">Posición del jugador al empezar.</param>
    /// <param name="centerX">Centro del recorrido.</param>
    /// <param name="closingSpeed">Velocidad a la que se acercan el jugador y los drones.</param>
    /// <returns>Posiciones de los obstáculos del tutorial.</returns>
    public static IEnumerable<Vector3> Positions(Vector3 start, float centerX, float closingSpeed)
    {
        yield return new Vector3(centerX, start.y, start.z + closingSpeed * FirstDroneSeconds);

        float rowZ = start.z + closingSpeed * RowSeconds;
        for (int lane = 0; lane < LaneCount; lane++)
        {
            yield return new Vector3(centerX + (lane - 1) * LaneSpacing, start.y, rowZ);
        }
    }
}
