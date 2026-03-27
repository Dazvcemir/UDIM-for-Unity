using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;


[CreateAssetMenu(fileName = "UDIM_Creator",
    menuName = "UDIM/Creator")]
public class UDIM_Creator : ScriptableObject
{
    public int platformMaxResolution = 16384;
    
    public UdimDataMode udimDataMode=UdimDataMode.MultiTexture;
    public enum UdimDataMode
    {
        MultiTexture,Asset
    }

    //public bool SaveInNewFolder;

    public bool AutoSetImporter=true;

    public bool SavingDebug;
    
    public string multiTextureMode="png";
    
    public Texture2D[] Textures;

    public List<UdimGroup> UdimGroups;
}

[Serializable]
public class UdimGroup
{
    public string KeyName;
    public string path;
    public bool IsNormal;
    public bool MinOrMaxResolution=true;
    public List<Texture2D> TextureList;
    public Vector2Int Arrange2D;
}


[CustomEditor(typeof(UDIM_Creator))]
public class UDIM_Creator_Editor : Editor
{
    private UDIM_Creator GameComponent;
    private bool help;
    string multTextureDebugLog="";
    
    private struct TextureImporterInfoCopy
    {
        public TextureImporterType textureType;
        public TextureImporterCompression textureCompression;
    }
    
    private void OnEnable()
    {
        GameComponent = (UDIM_Creator)target;
    }
    
    int sort = -1;
    public override void OnInspectorGUI()
    {

        if (!help&&GUILayout.Button("HELP ME"))
        {
            help = true;
        }

        if (help)
        {
            GUILayout.Label("----------------------------------------------------------");
            GUILayout.Label("不知道怎么用的话，打开该链接↓，找相关视频");
            GUILayout.TextArea("https://space.bilibili.com/3690993706600988");
            GUILayout.Label("如果插件对你有帮助，给我点个赞，点个关注");
            GUILayout.Label(" ");
            GUILayout.Label("本插件本来应该在AssetStore发布，但沟槽的Unity改变了国区政策");
            GUILayout.Label("中国账户已经不允许在AssetStore发布内容，请各位尽早转行学UE");
            
            
            if (GUILayout.Button("Close HELP"))
            {
                help = false;
            }
            
            GUILayout.Label("----------------------------------------------------------"); 
        }
        
        
        DrawDefaultInspector();

        if (GameComponent.Textures==null||GameComponent.Textures.Length==0)
        {
            GUILayout.Label("------------------------------------");
            GUILayout.Label("Debug Area:");
            GUILayout.Label("请先向【Texture】拖入你想处理的全部贴图");
            GUILayout.Label("------------------------------------");
            return;
        }

        
        if (GUILayout.Button("更新UDIM组数据"))
        {
            if (GameComponent.Textures!=null)
            {
                GameComponent.UdimGroups = new List<UdimGroup>();

                foreach (var texData in GameComponent.Textures)
                {
                    string[] path = AssetDatabase.GetAssetPath(texData).Split("/");
                    string pathName = path[path.Length-1];
                    string[] name_UDIM_format = pathName.Split(".");
                    string[] path_UDIM_format = AssetDatabase.GetAssetPath(texData).Split(".");

                    EditorGUILayout.LabelField(AssetDatabase.GetAssetPath(texData));
                    
                    sort = -1;

                    for (int i = 0; i < GameComponent.UdimGroups.Count; i++)
                    {
                        if (path_UDIM_format[0].Equals(GameComponent.UdimGroups[i].path))
                        {
                            sort = i;
                            break;
                        }
                    }

                    if (sort>=0)
                    {
                        GameComponent.UdimGroups[sort].TextureList.Add(texData);
                    }
                    else
                    {
                        
                        UdimGroup udimGroup = new UdimGroup();
                        
                        udimGroup.KeyName = name_UDIM_format[0];
                        udimGroup.path = path_UDIM_format[0];
                        udimGroup.TextureList = new List<Texture2D>();
                        udimGroup.TextureList.Add(texData);
                        GameComponent.UdimGroups.Add(udimGroup);
                    }
                }
                    
                    
                foreach (var group in GameComponent.UdimGroups)
                {
                    if ( group.TextureList[0].name.IndexOf("Normal")>0||group.TextureList[0].name.IndexOf("normal")>0)
                    {
                        group.IsNormal = true;
                        break;
                    }
                }
            }
        }

        if (this.GameComponent.udimDataMode==UDIM_Creator.UdimDataMode.Asset)
        {
            if (GUILayout.Button("保存为Unity序列化的.asset数据"))
            {
                if (GameComponent.UdimGroups!=null)
                {
                    if (GameComponent.AutoSetImporter)
                        AutoPreJob();
                    foreach (var UdimGroup in GameComponent.UdimGroups)
                    {
                        CreateTextureArr_Serializable(UdimGroup.TextureList,UdimGroup.path+"[UDIM].asset",UdimGroup.IsNormal);
                    }
                    
                    AssetDatabase.SaveAssets();
                    if (GameComponent.AutoSetImporter)
                        AutoPostJob();
                }
            }
        }

        if (this.GameComponent.udimDataMode==UDIM_Creator.UdimDataMode.MultiTexture)
        {
            if (GameComponent.UdimGroups != null && this.GameComponent.UdimGroups.Count>0)
            {
                if (GUILayout.Button("保存为多贴图数据"))
                {
                    if (GameComponent.AutoSetImporter)
                        AutoPreJob();

                    save_UDIM_As_MultImage();

                    if (GameComponent.AutoSetImporter)
                        AutoPostJob();
                }

                if (GameComponent.SavingDebug)
                {
                    GUILayout.Label("MultiTexture DebugArea:");
                    GUILayout.Label("-----------------------------------");
                    GUILayout.Label(multTextureDebugLog);
                    GUILayout.Label("-----------------------------------");
                }
            }
        }
    }


    void save_UDIM_As_MultImage()
    {
        multTextureDebugLog="";
        int debugNum = 0;
        for (var i = 0; i < GameComponent.UdimGroups.Count; i++)
        {
            int num=CreateTextureArr_MultImage( GameComponent.UdimGroups[i]);//生成UDIM文件

            switch (num)
            {
                case 0:
                    multTextureDebugLog += "第" + i + "个：" + GameComponent.UdimGroups[i].KeyName + "-以MultiTexture形式保存正常"+'\n';
                    break;
                case 1:
                    multTextureDebugLog += "第" + i + "个：" + GameComponent.UdimGroups[i].KeyName + "-以MultiTexture形式保存Bug:组内贴图数量为0"+'\n';
                    break;
                case 2:
                    multTextureDebugLog += "第" + i + "个：" + GameComponent.UdimGroups[i].KeyName + "-以MultiTexture形式保存Bug:二维排列不合法，考虑可能超出了最大允许的贴图数量"+'\n';
                    break;
                case 3:
                    multTextureDebugLog += "第" + i + "个：" + GameComponent.UdimGroups[i].KeyName + "-以MultiTexture形式保存Bug:错误的【multiTextureMode】格式输入"+'\n';
                    break;
            }

            debugNum += num;
        }

        if (debugNum==0)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            MultiTextureImporterSetting();//设置生成的UDIM文件的Importer
        }
    }

    /// <summary>
    /// 按照.asset方式存储
    /// </summary>
    void CreateTextureArr_Serializable(List<Texture2D> sourceTextures,string path,bool IsNormal)
    {
        if (sourceTextures.Count == 0)
        {
            return;
        }

        //Create texture2DArray
        Texture2DArray texture2DArray= new Texture2DArray(sourceTextures[0].width,
            sourceTextures[0].height, sourceTextures.Count, sourceTextures[0].format, true, IsNormal);
        // Apply settings
        texture2DArray.filterMode = FilterMode.Bilinear;
        texture2DArray.wrapMode = TextureWrapMode.Repeat;

        for (int i = 0; i < sourceTextures.Count; i++)
        {
            for (int m = 0; m < sourceTextures[i].mipmapCount; m++)
            {
                Graphics.CopyTexture(sourceTextures[i], 0, m, texture2DArray, i, m);
            }
        }

        // Apply our changes
        texture2DArray.Apply(false);
        
        ////Save 
        texture2DArray.Apply (false, true);
        var existing = AssetDatabase.LoadAssetAtPath<Texture2DArray> (path);
        if (existing != null)
        {
            texture2DArray.name = existing.name;

            EditorUtility.CopySerialized (texture2DArray, existing);
        }
        else
        {
            AssetDatabase.CreateAsset (texture2DArray, path);
        }
    }

    void AutoPreJob()
    {
        originalImporters = new List<TextureImporterInfoCopy[]>();
        for (var i = 0; i < GameComponent.UdimGroups.Count; i++)
        {
            TextureImporterInfoCopy[] ImporterCopy = new TextureImporterInfoCopy[GameComponent.UdimGroups[i].TextureList.Count];
                        
            for (int j = 0; j < ImporterCopy.Length; j++)//缓存用户原来设置的精度
            {
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(GameComponent.UdimGroups[i].TextureList[j]));
                            
                ImporterCopy[i].textureType = importer.textureType;//设置Type
                ImporterCopy[i].textureCompression = importer.GetDefaultPlatformTextureSettings().textureCompression;//设置压缩精度

                if (GameComponent.UdimGroups[i].IsNormal)
                {
                    importer.textureType = TextureImporterType.Default;
                }
                            
                TextureImporterPlatformSettings platformSettings = importer.GetDefaultPlatformTextureSettings();
                platformSettings.textureCompression = TextureImporterCompression.Uncompressed;//设置为无压缩
                importer.SetPlatformTextureSettings(platformSettings);
                importer.SaveAndReimport();
            }
            originalImporters.Add(ImporterCopy);
        }
    }
    void AutoPostJob()
    {
        for (var i = 0; i < GameComponent.UdimGroups.Count; i++)
        {
            TextureImporterInfoCopy[] ImporterCopy = originalImporters[i];
                        
            for (int j = 0; j < ImporterCopy.Length; j++) //将原始数据设置为无压缩最高精度
            {
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(GameComponent.UdimGroups[i].TextureList[j]));
                            
                importer.textureType =  ImporterCopy[i].textureType;
                            
                TextureImporterPlatformSettings platformSettings = importer.GetDefaultPlatformTextureSettings();
                platformSettings.textureCompression = ImporterCopy[i].textureCompression;//设置为无压缩
                
                /*经过测试，这玩意元数据压缩了也不会影响文件储存效率所以设置为无压缩↑
                if (GameComponent.UdimGroups[i].IsNormal)
                {
                    TextureImporterCompression textureCompression = platformSettings.textureCompression;
                    if (textureCompression is TextureImporterCompression.Compressed or TextureImporterCompression.CompressedLQ)
                    {
                        platformSettings.textureCompression = TextureImporterCompression.CompressedHQ;
                        importer.SetPlatformTextureSettings(platformSettings);
                    }
                }*/
                
                
                
                importer.SetPlatformTextureSettings(platformSettings);
                importer.SaveAndReimport();
            }
        }
            
        originalImporters.Clear();
    }


    int CreateTextureArr_MultImage(UdimGroup udimGroup)
    {
        if (udimGroup.TextureList.Count == 0)
        {
            return 1;
        }

        Texture2D MultImage;
        Vector2Int ArraySize;
        
        //TODO-这里需要解决是按照最小分辨率还是最大分辨率完成的问题
        Vector2Int TextureResolution=new Vector2Int(udimGroup.TextureList[0].width,udimGroup.TextureList[0].height);
        
        ArraySize = Get2DArrange(TextureResolution,udimGroup.TextureList.Count(), GameComponent.platformMaxResolution);
        udimGroup.Arrange2D = ArraySize;

        if (ArraySize.x==-1||ArraySize.y==-1)
        {
            return 2;
        }
        
        MultImage = new Texture2D(TextureResolution.x * ArraySize.x, TextureResolution.y * ArraySize.y);


        for (int y = 0; y < ArraySize.y; y++)
        {
            for (int x = 0; x < ArraySize.x; x++)
            {
                if (x+y*ArraySize.x<udimGroup.TextureList.Count)
                {
                    MultImage.SetPixels(x*udimGroup.TextureList[0].width,(ArraySize.y-1-y)*udimGroup.TextureList[0].height,udimGroup.TextureList[0].width,udimGroup.TextureList[0].height,CopyWithOutReadable(udimGroup.TextureList[x+y*ArraySize.x]).GetPixels());
                }
            }
        }

        MultImage.filterMode = udimGroup.TextureList[0].filterMode;
        MultImage.wrapMode = udimGroup.TextureList[0].wrapMode;
        
        
        MultImage.Apply();
        
        byte[] bytes;
        if (GameComponent.multiTextureMode=="jpg")
        {
            bytes=MultImage.EncodeToJPG();
        }
        else if (GameComponent.multiTextureMode=="png")
        {
            bytes=MultImage.EncodeToPNG();
        }
        else if (GameComponent.multiTextureMode=="tga")
        {
            bytes=MultImage.EncodeToTGA();
        }
        else if (GameComponent.multiTextureMode=="exr")
        {
            bytes=MultImage.EncodeToEXR();
        }
        else
        {
            return 3;
        }
        
        
        File.WriteAllBytes(udimGroup.path + "[UDIM]."+GameComponent.multiTextureMode,bytes);
        

        return 0;
    }
    

    private static Texture2D CopyWithOutReadable(Texture2D originData)
    {
        RenderTexture tmp = RenderTexture.GetTemporary(originData.width, originData.height, 0);
        Graphics.Blit(originData, tmp);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = tmp;
        Texture2D myTexture2D = new Texture2D(originData.width, originData.height);
        myTexture2D.ReadPixels(new Rect(0, 0, tmp.width, tmp.height), 0, 0);
        myTexture2D.Apply();
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(tmp);
        return myTexture2D;
    }


    private List<TextureImporterInfoCopy[]> originalImporters;


    void MultiTextureImporterSetting()
    {
        foreach (var udimGroup in GameComponent.UdimGroups)
        {
            TextureImporter importer= (TextureImporter)AssetImporter.GetAtPath(udimGroup.path+"[UDIM]."+GameComponent.multiTextureMode);


            
            importer.textureShape = TextureImporterShape.Texture2DArray;

            if (udimGroup.IsNormal)
            {
                importer.textureType = TextureImporterType.NormalMap;

                /*
                importer.sRGBTexture = true;
                TextureImporterPlatformSettings platformSettings = importer.GetDefaultPlatformTextureSettings();
                TextureImporterCompression textureCompression = platformSettings.textureCompression;

                // 判断压缩类型是否为普通压缩或低质量压缩,如果是无压缩状态则保留设置
                if (textureCompression is TextureImporterCompression.Compressed or TextureImporterCompression.CompressedLQ)
                {
                    platformSettings.textureCompression = TextureImporterCompression.CompressedHQ;
                    importer.SetPlatformTextureSettings(platformSettings);
                }*/
            }

            var serializedTextureArrayImporter = new SerializedObject(importer);
            var flipbookColumnsProperty = serializedTextureArrayImporter.FindProperty("m_FlipbookColumns");
            flipbookColumnsProperty.intValue = udimGroup.Arrange2D.x;
            var flipbookRowsProperty = serializedTextureArrayImporter.FindProperty("m_FlipbookRows");
            flipbookRowsProperty.intValue = udimGroup.Arrange2D.y;

            importer.maxTextureSize = udimGroup.TextureList[0].width;
            serializedTextureArrayImporter.ApplyModifiedProperties();  
            
            importer.SaveAndReimport();
        }
    }


    /// <summary>
    /// 计算多张等分辨率图片拼接成大图的最优行列排列
    /// </summary>
    /// <param name="resolution">单张图片的分辨率（宽, 高）</param>
    /// <param name="count">图片总数</param>
    /// <param name="maxResolution">拼接后大图的单边最大分辨率</param>
    /// <returns>最优行列数，无法满足时返回(-1,-1)</returns>
    Vector2Int Get2DArrange(Vector2Int resolution, int count, int maxResolution)
    {
        // 处理边界情况：图片数量为0或负数时直接返回无效值
        if (count <= 0)
        {
            return new Vector2Int(-1, -1);
        }

        // 计算单行/单列最多能放的图片数量
        int maxCols = maxResolution / resolution.x; // 列数（宽度方向）
        int maxRows = maxResolution / resolution.y; // 行数（高度方向）

        // 边界校验：如果单行或单列连1张都放不下，直接返回无效值
        if (maxCols <= 0 || maxRows <= 0)
        {
            return new Vector2Int(-1, -1);
        }

        // 初始化最优解变量
        Vector2Int bestArrange = new Vector2Int(-1, -1);
        int minEmpty = int.MaxValue; // 最小空位数
        float bestSquareRatio = float.MaxValue; // 最接近正方形的比值（行列比的绝对值-1）

        // 遍历所有可能的行列组合
        for (int rows = 1; rows <= maxRows; rows++)
        {
            for (int cols = 1; cols <= maxCols; cols++)
            {
                // 跳过无法容纳所有图片的组合
                if (rows * cols < count)
                {
                    continue;
                }

                // 计算当前组合的空位数
                int empty = rows * cols - count;

                // 计算当前组合的"正方形程度"：|行数/列数 - 1| 越小越接近正方形
                float squareRatio = Mathf.Abs((float)rows / cols - 1f);

                // 筛选最优组合
                if (empty < minEmpty)
                {
                    // 空位数更少，更新最优解
                    minEmpty = empty;
                    bestSquareRatio = squareRatio;
                    bestArrange = new Vector2Int(cols, rows);
                }
                else if (empty == minEmpty)
                {
                    // 空位数相同，选更接近正方形的
                    if (squareRatio < bestSquareRatio)
                    {
                        bestSquareRatio = squareRatio;
                        bestArrange = new Vector2Int(cols, rows);
                    }
                }
            }
        }

        // 如果找到有效解则返回，否则返回(-1,-1)
        return bestArrange.x == -1 ? new Vector2Int(-1, -1) : bestArrange;
    }
}

