using System;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

public static class MeshUtilities
{
    public static Mesh CreateMeshFromHeightMap(float[,] heightMap, float width)
    {
        
        if (heightMap == null)
            return null;

        Mesh mesh = new Mesh();
        int rows = heightMap.GetLength(0);
        int cols = heightMap.GetLength(1);
    
        // Create vertices
        Vector3[] vertices = new Vector3[rows * cols];
        float cellWidth = width / (cols - 1);
        float cellHeight = width / (rows - 1); // Using width to maintain square aspect ratio

        if (rows * cols > Int16.MaxValue)
        {
            mesh.indexFormat = IndexFormat.UInt32; //Needed when the heightmap is too big
        }
        
        //Vertex generation
        for (int i = 0; i < rows; i++)
        {
            for (int j = 0; j < cols; j++)
            {
                int index = i * cols + j;
                vertices[index] = new Vector3(
                    j * cellWidth - width / 2f,  // Center the mesh on x-axis
                    heightMap[i, j],
                    i * cellHeight - width / 2f  // Center the mesh on z-axis
                );
            }
        }
    
        // Create triangles
        int[] triangles = new int[(rows - 1) * (cols - 1) * 6];
        int triIndex = 0;
    
        //Quad generation(pairs of triangles)
        for (int i = 0; i < rows - 1; i++)
        {
            for (int j = 0; j < cols - 1; j++)
            {
                int topLeft = i * cols + j;
                int topRight = topLeft + 1;
                int bottomLeft = (i + 1) * cols + j;
                int bottomRight = bottomLeft + 1;
            
                // First triangle
                triangles[triIndex++] = topLeft;
                triangles[triIndex++] = bottomLeft;
                triangles[triIndex++] = topRight;
            
                // Second triangle
                triangles[triIndex++] = topRight;
                triangles[triIndex++] = bottomLeft;
                triangles[triIndex++] = bottomRight;
            }
        }
    
        // Create and assign mesh
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }
    
    public static Mesh CreateSphereFromHeightMap(float[,] heightMap, float radius, int meshResolution = 0)
    {
        if (heightMap == null)
            return null;
    
        Mesh mesh = new Mesh();
        
        // Use provided resolution or default to heightmap size
        int resolution = meshResolution > 0 ? meshResolution : heightMap.GetLength(0);
        int heightMapWidth = heightMap.GetLength(1);
        int heightMapHeight = heightMap.GetLength(0);
    
        int verticesPerFace = resolution * resolution;
        int totalVertices = verticesPerFace * 6;
        int trianglesPerFace = (resolution - 1) * (resolution - 1) * 6;
    
        if (totalVertices > Int16.MaxValue)
        {
            mesh.indexFormat = IndexFormat.UInt32;
        }
    
        Vector3[] vertices = new Vector3[totalVertices];
        Vector2[] uvs = new Vector2[totalVertices];
        int[] triangles = new int[trianglesPerFace * 6];
    
        Vector3[] faceNormals = {
            Vector3.right, Vector3.left,
            Vector3.up, Vector3.down,
            Vector3.forward, Vector3.back
        };
    
        Vector3[] faceAxisA = {
            Vector3.up, Vector3.up,
            Vector3.forward, Vector3.forward,
            Vector3.up, Vector3.up
        };
    
        Vector3[] faceAxisB = {
            Vector3.forward, Vector3.back,
            Vector3.right, Vector3.left,
            Vector3.left, Vector3.right
        };
    
        int vertexIndex = 0;
        int triIndex = 0;
    
        // Pre-calculate pole heights (average of top/bottom rows)
        float northPoleHeight = 0f;
        float southPoleHeight = 0f;
        for (int x = 0; x < heightMapWidth; x++)
        {
            northPoleHeight += heightMap[0, x];
            southPoleHeight += heightMap[heightMapHeight - 1, x];
        }
        northPoleHeight /= heightMapWidth;
        southPoleHeight /= heightMapWidth;
    
        for (int face = 0; face < 6; face++)
        {
            int faceStartVertex = face * verticesPerFace;
    
            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float percentX = x / (float)(resolution - 1);
                    float percentY = y / (float)(resolution - 1);
                    float nx = percentX * 2f - 1f;
                    float ny = percentY * 2f - 1f;
    
                    Vector3 pointOnCube = faceNormals[face] +
                                          faceAxisA[face] * ny +
                                          faceAxisB[face] * nx;
    
                    Vector3 pointOnSphere = pointOnCube.normalized;
    
                    // Convert sphere position to spherical UV coordinates
                    float u = 0.5f + Mathf.Atan2(pointOnSphere.z, pointOnSphere.x) / (2f * Mathf.PI);
                    float v = 0.5f - Mathf.Asin(Mathf.Clamp(pointOnSphere.y, -1f, 1f)) / Mathf.PI;
    
                    // Handle poles - blend to average height near poles
                    float height;
                    float poleThreshold = 0.05f; // How close to pole before blending
                    
                    if (v < poleThreshold)
                    {
                        // Near north pole - blend between sampled height and pole average
                        float blend = v / poleThreshold;
                        float sampledHeight = SampleHeightMapBilinear(heightMap, u, v);
                        height = Mathf.Lerp(northPoleHeight, sampledHeight, blend);
                    }
                    else if (v > 1f - poleThreshold)
                    {
                        // Near south pole - blend between sampled height and pole average
                        float blend = (1f - v) / poleThreshold;
                        float sampledHeight = SampleHeightMapBilinear(heightMap, u, v);
                        height = Mathf.Lerp(southPoleHeight, sampledHeight, blend);
                    }
                    else
                    {
                        height = SampleHeightMapBilinear(heightMap, u, v);
                    }
    
                    vertices[vertexIndex] = pointOnSphere * (radius + height);
                    uvs[vertexIndex] = new Vector2(u, v);
    
                    vertexIndex++;
                }
            }
    
            for (int y = 0; y < resolution - 1; y++)
            {
                for (int x = 0; x < resolution - 1; x++)
                {
                    int topLeft = faceStartVertex + y * resolution + x;
                    int topRight = topLeft + 1;
                    int bottomLeft = topLeft + resolution;
                    int bottomRight = bottomLeft + 1;
    
                    triangles[triIndex++] = topLeft;
                    triangles[triIndex++] = bottomLeft;
                    triangles[triIndex++] = topRight;
    
                    triangles[triIndex++] = topRight;
                    triangles[triIndex++] = bottomLeft;
                    triangles[triIndex++] = bottomRight;
                }
            }
        }
    
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    
        return mesh;
    }
    
    private static float SampleHeightMapBilinear(float[,] heightMap, float u, float v)
    {
        int width = heightMap.GetLength(1);
        int height = heightMap.GetLength(0);
        
        // Scale UV to heightmap coordinates
        float fx = u * width;
        float fy = v * height;
        
        // Get integer and fractional parts
        int x0 = Mathf.FloorToInt(fx);
        int y0 = Mathf.FloorToInt(fy);
        float fracX = fx - x0;
        float fracY = fy - y0;
        
        // Wrap coordinates for tiling
        x0 = ((x0 % width) + width) % width;
        y0 = ((y0 % height) + height) % height;
        int x1 = (x0 + 1) % width;
        int y1 = (y0 + 1) % height;
        
        // Sample four corners
        float h00 = heightMap[y0, x0];
        float h10 = heightMap[y0, x1];
        float h01 = heightMap[y1, x0];
        float h11 = heightMap[y1, x1];
        
        // Bilinear interpolation
        float h0 = Mathf.Lerp(h00, h10, fracX);
        float h1 = Mathf.Lerp(h01, h11, fracX);
        return Mathf.Lerp(h0, h1, fracY);
    }
}