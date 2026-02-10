using System;
using System.Numerics;
using UnityEngine;
using MathNet.Numerics;
using MathNet.Numerics.IntegralTransforms;
using MathNet.Numerics.LinearAlgebra;
using TMPro;
using UnityEngine.UI;

public class FFTTerrainGenerator : MonoBehaviour
{
    private float[,] HeightMap;
    private Matrix<Complex> ComplexHeightMap;
    [SerializeField] private float Height;
    [SerializeField] private float Width;
    [SerializeField, Range(0, 1)] private float FractalDimension;
    [SerializeField] private int Exponent;
    [SerializeField] private MeshFilter MeshFilter;
    [SerializeField] private int Seed;
    [SerializeField] private bool IsSpherical;
    [SerializeField] private TMP_InputField ExponentInput;
    [SerializeField] private TMP_InputField HeightInput;
    [SerializeField] private Slider FractalDimensionInput;
    
    
    private float TimeAtStartOfGeneration;

    public void Generate(bool useParamPanel)
    {
        if (useParamPanel)
        {
            Exponent = ExponentInput.text != "" ? int.Parse(ExponentInput.text) : Exponent;
            Height = HeightInput.text != "" ? float.Parse(HeightInput.text) : Height;
            FractalDimension = FractalDimensionInput.value;
        }
        else
        {
            ExponentInput.text = Exponent.ToString();
            HeightInput.text = Height.ToString("F2");
            FractalDimensionInput.value = FractalDimension;
        }
        TimeAtStartOfGeneration = Time.realtimeSinceStartup;
        UpdateTerrain();
        ApplyTerrainToMesh();
        GeneratorController.Instance.TimeToGenerate = Time.realtimeSinceStartup - TimeAtStartOfGeneration;
    }
    
    private void UpdateTerrain()
    {
        int size = 1 << Exponent; // N - must be power of 2
        
        // Create frequency domain data as 1D array
        Complex[] A = new Complex[size * size];
        System.Random random = new System.Random(GeneratorController.Instance.Seed);
        
        // Helper functions to access 1D array as 2D, because Math.NET support 2D Complex(On Mac, on Windows there's a way)
        Complex GetA(int x, int y) => A[x * size + y];
        void SetA(int x, int y, Complex value) => A[x * size + y] = value;
        
        // Gaussian random variate
        float Gauss()
        {
            // Box-Muller transform
            float u1 = (float)random.NextDouble();
            float u2 = (float)random.NextDouble();
            return Mathf.Sqrt(-2.0f * Mathf.Log(u1)) * Mathf.Cos(2.0f * Mathf.PI * u2);
        }
        
        // First loop: fill first quadrant and mirror
        for (int i = 0; i <= size / 2; i++)
        {
            for (int j = 0; j <= size / 2; j++)
            {
                float phase = 2.0f * Mathf.PI * (float)random.NextDouble();
                float rad;
                
                if (i != 0 || j != 0)
                {
                    rad = Mathf.Pow(i * i + j * j, -(FractalDimension + 1.0f) / 2.0f) * Gauss();
                }
                else
                {
                    rad = 0;
                }
                
                Complex value = new Complex(rad * Mathf.Cos(phase), rad * Mathf.Sin(phase));
                SetA(i, j, value);
                
                int i0 = (i == 0) ? 0 : size - i;
                int j0 = (j == 0) ? 0 : size - j;
                SetA(i0, j0, Complex.Conjugate(value));
            }
        }
        
        // Set Nyquist frequencies to real values
        SetA(size / 2, 0, new Complex(GetA(size / 2, 0).Real, 0));
        SetA(0, size / 2, new Complex(GetA(0, size / 2).Real, 0));
        SetA(size / 2, size / 2, new Complex(GetA(size / 2, size / 2).Real, 0));
        
        // Second loop: fill remaining quadrants
        for (int i = 1; i <= size / 2 - 1; i++)
        {
            for (int j = 1; j <= size / 2 - 1; j++)
            {
                float phase = 2.0f * Mathf.PI * (float)random.NextDouble();
                float rad = Mathf.Pow(i * i + j * j, -(FractalDimension + 1.0f) / 2.0f) * Gauss();
                
                Complex value = new Complex(rad * Mathf.Cos(phase), rad * Mathf.Sin(phase));
                SetA(i, size - j, value);
                SetA(size - i, j, Complex.Conjugate(value));
            }
        }
        
        // Apply inverse FFT (rows then columns)
        Complex[] rowData = new Complex[size];
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
                rowData[j] = A[i * size + j];
            
            Fourier.Inverse(rowData, FourierOptions.Default);
            
            for (int j = 0; j < size; j++)
                A[i * size + j] = rowData[j];
        }
        
        Complex[] colData = new Complex[size];
        for (int j = 0; j < size; j++)
        {
            for (int i = 0; i < size; i++)
                colData[i] = A[i * size + j];
            
            Fourier.Inverse(colData, FourierOptions.Default);
            
            for (int i = 0; i < size; i++)
                A[i * size + j] = colData[i];
        }
        
        // Extract real part and normalize
        HeightMap = new float[size, size];
        float minHeight = float.MaxValue;
        float maxHeight = float.MinValue;
        
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                float h = (float)A[i * size + j].Real;
                minHeight = Mathf.Min(minHeight, h);
                maxHeight = Mathf.Max(maxHeight, h);
            }
        }
        
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                HeightMap[i, j] = ((float)A[i * size + j].Real - minHeight) /
                                 (maxHeight - minHeight) * Height;
            }
        }
    }
    
    
    private void ApplyTerrainToMesh()
    {
        Mesh mesh;
        if(IsSpherical) mesh = MeshUtilities.CreateSphereFromHeightMap(HeightMap, Width);
        else mesh = MeshUtilities.CreateMeshFromHeightMap(HeightMap, Width);
        MeshFilter.mesh = mesh;
    }
}
