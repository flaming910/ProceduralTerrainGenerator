using System;
using System.Numerics;
using UnityEngine;
using MathNet.Numerics.IntegralTransforms;
using TMPro;
using UnityEngine.UI;

public class MultiFractalTerrainGenerator : MonoBehaviour
{
    private float[,] HeightMap;
    [SerializeField] private int Exponent;
    [SerializeField] private float Height;
    [SerializeField] private float Width;
    [SerializeField, Range(1.01f, 2f)] private float Alpha = 1.5f; // Levy stability parameter
    [SerializeField, Range(0.01f, 1f)] private float C1 = 0.1f; // Sparseness parameter
    [SerializeField, Range(0f, 1f)] private float H = 0.5f; // Hurst exponent
    [SerializeField] private int Seed;
    [SerializeField] private MeshFilter MeshFilter;
    [SerializeField] private bool IsSpherical;
    [SerializeField] private TMP_InputField ExponentInput;
    [SerializeField] private TMP_InputField HeightInput;
    [SerializeField] private Slider AlphaInput;
    [SerializeField] private Slider C1Input;
    [SerializeField] private Slider HInput;
    
    
    private float TimeAtStartOfGeneration;

    public void Generate(bool useParamPanel)
    {
        if (useParamPanel)
        {
            Exponent = ExponentInput.text != "" ? int.Parse(ExponentInput.text) : Exponent;
            Height = HeightInput.text != "" ? float.Parse(HeightInput.text) : Height;
            Alpha = AlphaInput.value;
            C1 = C1Input.value;
            H = HInput.value;
        }
        else
        {
            ExponentInput.text = Exponent.ToString();
            HeightInput.text = Height.ToString("F2");
            AlphaInput.value = Alpha;
            C1Input.value = C1;
            HInput.value = H;
        }
        TimeAtStartOfGeneration = Time.realtimeSinceStartup;
        UpdateTerrain();
        ApplyTerrainToMesh();
        GeneratorController.Instance.TimeToGenerate = Time.realtimeSinceStartup - TimeAtStartOfGeneration;
    }

    private void UpdateTerrain()
    {
        
        int size = 1 << Exponent;
        System.Random random = new System.Random(GeneratorController.Instance.Seed);
        // Stage 1: Generate Levy noise field
        float[,] levyNoise = GenerateLevyNoise(size, random);
        
        // Stage 2 & 3: Apply multiscaling filter and exponentiate in frequency domain
        Complex[] field = ApplyMultiscalingFilter(levyNoise, size);
        
        // Stage 4: Fractal integration
        float beta = 2f * H + 1f;
        ApplyFractalIntegration(field, size, beta);
        
        // Extract and normalize heightmap
        HeightMap = ExtractAndNormalize(field, size);
    }

    private float[,] GenerateLevyNoise(int size, System.Random random)
    {
        float[,] noise = new float[size, size];
        
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                // Generate Lévy-stable random variable using Chambers-Mallows-Stuck method
                noise[i, j] = GenerateLevyRandom(random);
            }
        }
        
        return noise;
    }

    private float GenerateLevyRandom(System.Random random)
    {
        // Chambers-Mallows-Stuck algorithm for symmetric α-stable distribution
        float u = (float)(random.NextDouble() * Mathf.PI - Mathf.PI / 2f);
        float w = -Mathf.Log((float)random.NextDouble() + 1e-10f);
        
        if (Mathf.Abs(Alpha - 1f) < 0.01f)
        {
            return Mathf.Tan(u);
        }
        
        float factor = Mathf.Sin(Alpha * u) / Mathf.Pow(Mathf.Cos(u), 1f / Alpha);
        float exp = Mathf.Pow(Mathf.Cos(u - Alpha * u) / w, (1f - Alpha) / Alpha);
        
        return factor * exp;
    }

    private Complex[] ApplyMultiscalingFilter(float[,] noise, int size)
    {
        Complex[] A = new Complex[size * size];
        
        // Convert to frequency domain
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                A[i * size + j] = new Complex(noise[i, j], 0);
            }
        }
        
        // Forward FFT (rows then columns)
        FFT2D(A, size, false);
        
        // Apply K(q) filter: K(q) = C1/(α-1) * (q^α - q)
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                int fi = i <= size / 2 ? i : i - size;
                int fj = j <= size / 2 ? j : j - size;
                float freq = Mathf.Sqrt(fi * fi + fj * fj);
                
                if (freq > 0)
                {
                    // Multiscaling filter based on K(q)
                    float filter = (C1 / (Alpha - 1f)) * (Mathf.Pow(freq, Alpha) - freq);
                    filter = Mathf.Exp(-Mathf.Abs(filter) * 0.01f); // Normalize filter
                    A[i * size + j] *= filter;
                }
            }
        }
        
        // Inverse FFT
        FFT2D(A, size, true);
        
        // Stage 3: Exponentiate (ε_λ = N1 * e^Γ_λ)
        float maxVal = 0;
        for (int i = 0; i < size * size; i++)
        {
            maxVal = Mathf.Max(maxVal, Mathf.Abs((float)A[i].Real));
        }
        
        for (int i = 0; i < size * size; i++)
        {
            float normalized = (float)A[i].Real / (maxVal + 1e-10f);
            A[i] = new Complex(Mathf.Exp(normalized), 0);
        }
        
        return A;
    }

    private void ApplyFractalIntegration(Complex[] field, int size, float beta)
    {
        // Forward FFT
        FFT2D(field, size, false);
        
        // Apply 1/f^β filter
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                int fi = i <= size / 2 ? i : i - size;
                int fj = j <= size / 2 ? j : j - size;
                float freq = Mathf.Sqrt(fi * fi + fj * fj);
                
                if (freq > 0)
                {
                    float filter = 1f / Mathf.Pow(freq, beta / 2f);
                    field[i * size + j] *= filter;
                }
            }
        }
        
        // Inverse FFT
        FFT2D(field, size, true);
    }

    private void FFT2D(Complex[] data, int size, bool inverse)
    {
        Complex[] rowData = new Complex[size];
        Complex[] colData = new Complex[size];
        
        // Process rows
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
                rowData[j] = data[i * size + j];
            
            if (inverse)
                Fourier.Inverse(rowData, FourierOptions.Default);
            else
                Fourier.Forward(rowData, FourierOptions.Default);
            
            for (int j = 0; j < size; j++)
                data[i * size + j] = rowData[j];
        }
        
        // Process columns
        for (int j = 0; j < size; j++)
        {
            for (int i = 0; i < size; i++)
                colData[i] = data[i * size + j];
            
            if (inverse)
                Fourier.Inverse(colData, FourierOptions.Default);
            else
                Fourier.Forward(colData, FourierOptions.Default);
            
            for (int i = 0; i < size; i++)
                data[i * size + j] = colData[i];
        }
    }

    private float[,] ExtractAndNormalize(Complex[] field, int size)
    {
        float[,] heightMap = new float[size, size];
        float minH = float.MaxValue, maxH = float.MinValue;
        
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                float h = (float)field[i * size + j].Real;
                minH = Mathf.Min(minH, h);
                maxH = Mathf.Max(maxH, h);
            }
        }
        
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                heightMap[i, j] = ((float)field[i * size + j].Real - minH) / (maxH - minH) * Height;
            }
        }
        
        return heightMap;
    }

    private void ApplyTerrainToMesh()
    {
        Mesh mesh;
        if(IsSpherical) mesh = MeshUtilities.CreateSphereFromHeightMap(HeightMap, Width);
        else mesh = MeshUtilities.CreateMeshFromHeightMap(HeightMap, Width);
        MeshFilter.mesh = mesh;
    }
}
