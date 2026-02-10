using System;
using TMPro;
using UnityEngine;
using static MathHelper;
using Random = UnityEngine.Random;

public class MidpointFlatTerrainGenerator : MonoBehaviour
{
    private float[,] HeightMap;
    [SerializeField] private int Exponent;
    [SerializeField] private float Height;
    [SerializeField] private float Width;
    [SerializeField] private float BaseJitterVal;
    [SerializeField] private MeshFilter MeshFilter;
    [SerializeField] private TMP_InputField ExponentInput;
    [SerializeField] private TMP_InputField HeightInput;
    [SerializeField] private TMP_InputField JitterInput;
    
    
    private float TimeAtStartOfGeneration;

    public void Generate(bool useParamPanel)
    {
        if (useParamPanel)
        {
            Exponent = ExponentInput.text != "" ? int.Parse(ExponentInput.text) : Exponent;
            Height = HeightInput.text != "" ? float.Parse(HeightInput.text) : Height;
            BaseJitterVal = JitterInput.text != "" ? float.Parse(JitterInput.text) : BaseJitterVal;
        }
        else
        {
            ExponentInput.text = Exponent.ToString();
            HeightInput.text = Height.ToString("F2");
            JitterInput.text = BaseJitterVal.ToString("F2");
        }
        TimeAtStartOfGeneration = Time.realtimeSinceStartup;
        UpdateTerrain();
        ApplyTerrainToMesh();
        GeneratorController.Instance.TimeToGenerate = Time.realtimeSinceStartup - TimeAtStartOfGeneration;
    }

    private void UpdateTerrain()
    {
        int size = (int)Mathf.Pow(2, Exponent) + 1;
        HeightMap = new float[size, size];
        Random.InitState(GeneratorController.Instance.Seed);
        
        //Initialise corners
        HeightMap[0, 0] = Random.Range(0, Height);
        HeightMap[0, size - 1] = Random.Range(0, Height);
        HeightMap[size - 1, 0] = Random.Range(0, Height);
        HeightMap[size - 1, size - 1] = Random.Range(0, Height);
        
        //Iteratively apply midpoint displacement
        int stepSize = size - 1;
        float jitterVal = BaseJitterVal;
        while (stepSize > 1)
        {
            int halfStep = stepSize / 2;
            
            for (int i = 0; i < size - 1; i += stepSize)
            {
                for (int j = 0; j < size - 1; j += stepSize)
                {
                    // Calculate center point as average of 4 corners + jitter
                    int centerI = i + halfStep;
                    int centerJ = j + halfStep;
            
                    //Set center
                    HeightMap[centerI, centerJ] = Average4(
                        HeightMap[i, j],
                        HeightMap[i, j + stepSize],
                        HeightMap[i + stepSize, j],
                        HeightMap[i + stepSize, j + stepSize]
                    ) + Jitter(0f, jitterVal);
                    
                    //Set edges
                    //Top edge
                    if (HeightMap[i, centerJ] == 0f)
                        HeightMap[i, centerJ] = Average2(HeightMap[i, j], HeightMap[i, j + stepSize]) + Jitter(0f, jitterVal);

                    //Bottom edge
                    if (HeightMap[i + stepSize, centerJ] == 0f)
                        HeightMap[i + stepSize, centerJ] = Average2(HeightMap[i + stepSize, j], HeightMap[i + stepSize, j + stepSize]) + Jitter(0f, jitterVal);

                    //Left edge
                    if (HeightMap[centerI, j] == 0f)
                        HeightMap[centerI, j] = Average2(HeightMap[i, j], HeightMap[i + stepSize, j]) + Jitter(0f, jitterVal);

                    //Right edge
                    if (HeightMap[centerI, j + stepSize] == 0f)
                        HeightMap[centerI, j + stepSize] = Average2(HeightMap[i, j + stepSize], HeightMap[i + stepSize, j + stepSize]) + Jitter(0f, jitterVal);

                }
            }
            jitterVal /= 2;
            stepSize /= 2;
        }
    }

    private void ApplyTerrainToMesh()
    {
        Mesh mesh = MeshUtilities.CreateMeshFromHeightMap(HeightMap, Width);
        MeshFilter.mesh = mesh;
    }

    
}
