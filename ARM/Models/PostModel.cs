using Avalonia.Media;
using CommunityToolkit.Mvvm.Input;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ARM.Helpers;
using CommunityToolkit.Mvvm.ComponentModel;
using ARM.Services;

namespace ARM.Models
{
    public partial class PostModel : ObservableObject
    {
        //public int Post { get; set; }
        public int id { get; set; }
        public string VehicleNumber { get; set; }
        public string DriverName { get; set; }
        public int Volume { get; set; }
        public int Dose { get; set; }
        public int Earthed { get; set; }
        public string? ProductShortName { get; set; }
        public int? ProdColor { get; set; }

        public IBrush ProdForeground =>
            ProdColorMapper.FromIndex(ProdColor);
        public string VolumeInfo => $"{Volume}л / {Dose}л";

        public IRelayCommand? SelectPostCommand { get; set; }


        public short Place { get; set; }
        public short Post { get; set; }
        public short? Point { get; set; }
        public short? Side { get; set; }

        [ObservableProperty]
        private OpcTagModel _volumeTotalizer = new();

        /// <summary>
        /// 13 ячеек для отображения OPC значений
        /// </summary>
        public OpcTagModel[] CellTags { get; } = Enumerable.Range(0, 13).Select(_ => new OpcTagModel()).ToArray();

        /// <summary>
        /// Базовый путь к тегам поста (например "Configuration.Группа.Prompribor.Post1")
        /// </summary>
        public string TagBasePath { get; private set; } = "";

        private int _id;

        public int Id
        {
            get => _id;
            set
            {
                if (SetProperty(ref _id, value))
                {
                    // Update the tag base path and volume totalizer
                    TagBasePath = $"Configuration.Группа.Prompribor.Post{_id}";
                    if (VolumeTotalizer != null)
                    {
                        VolumeTotalizer.TagName = $"{TagBasePath}.TotalV";
                    }
                }
            }
        }

        /// <summary>
        /// Sets the tag name for the volume totalizer and base path
        /// </summary>
        /// <param name="postNumber">The post number to use in the tag name</param>
        public void SetVolumeTotalizerTagName(int postNumber)
        {
            TagBasePath = $"Configuration.Группа.Prompribor.Post{postNumber}";
            VolumeTotalizer.TagName = $"{TagBasePath}.TotalV";
        }

        /// <summary>
        /// Устанавливает тег для ячейки по индексу
        /// </summary>
        /// <param name="cellIndex">Индекс ячейки (0-12)</param>
        /// <param name="tagSuffix">Суффикс тега из menu.json (например "TotalV", "Temperature")</param>
        public void SetCellTag(int cellIndex, string tagSuffix)
        {
            if (cellIndex < 0 || cellIndex >= CellTags.Length) return;

            if (string.IsNullOrEmpty(tagSuffix))
            {
                CellTags[cellIndex].TagName = null;
                CellTags[cellIndex].Value = null;
            }
            else
            {
                CellTags[cellIndex].TagName = $"{TagBasePath}.{tagSuffix}";
            }
        }

        /// <summary>
        /// Получает суффикс тега для ячейки (без базового пути)
        /// </summary>
        public string? GetCellTagSuffix(int cellIndex)
        {
            if (cellIndex < 0 || cellIndex >= CellTags.Length) return null;
            var tagName = CellTags[cellIndex].TagName;
            if (string.IsNullOrEmpty(tagName) || string.IsNullOrEmpty(TagBasePath)) return null;

            var prefix = TagBasePath + ".";
            return tagName.StartsWith(prefix) ? tagName.Substring(prefix.Length) : tagName;
        }

        // Collection for multiple OPC tags
        public Dictionary<string, OpcTagModel> OpcTags { get; set; } = new Dictionary<string, OpcTagModel>();


        public short? FactVMethod { get; set; }
        public string LookupFactVMethod { get; set; } = "";

        public short? FactWMethod { get; set; }
        public string LookupFactWMethod { get; set; } = "";

        public short? Direction { get; set; }
        public string LookupDirection { get; set; } = "";

        public short? MachineType { get; set; }
        public string LookupMachineType { get; set; } = "";

        public bool? UserTypedTemperature { get; set; }
        public string LookupUserTypedTemperature { get; set; } = "";

        public short? UpDownFill { get; set; }
        public string LookupUpDownFill { get; set; } = "";

        public short? StartReversed { get; set; }
        public string LookupStartReversed { get; set; } = "";

        public short? CtrlType { get; set; }
        public string LookupCtrlType { get; set; } = "";

        public bool? KMXFill { get; set; }
        public short? IsEPost { get; set; }

        public short? Density { get; set; }
        public short? Temperature { get; set; }
        public short? LabDensity { get; set; }
        public short? LabTemperature { get; set; }
        public int? Tank { get; set; }
        public int? HydroMeter { get; set; }
        public int? MType { get; set; }
        public long? LastRecordBUIJournal { get; set; }
        public decimal? TotalVLast { get; set; }

        // Для отслеживания, новая строка или нет
        public int OriginalPost { get; set; }


        [ObservableProperty]
        private bool isSelected;


        // --- Lookup источники ---
        public List<LookupItem> FactVMethodsLookup { get; set; }
        public List<LookupItem> FactWMethodsLookup { get; set; }
        public List<LookupItem> DirectionsLookup { get; set; }
        public List<LookupItem> MachineTypesLookup { get; set; }
        public List<LookupItem> CtrlTypesLookup { get; set; }
        public List<LookupItem> UpDownFillsLookup { get; set; }
        public List<LookupItem> UserTypedTemperaturesLookup { get; set; }
        public List<LookupItem> StartReversedsLookup { get; set; }

        // --- SelectedItem для ComboBox ---
        //public LookupItem SelectedFactVMethod
        //{
        //    get => FactVMethodsLookup.FirstOrDefault(x => x.Id == (FactVMethod ?? 0));
        //    set
        //    {
        //        if (value != null)
        //            FactVMethod = (short)value.Id;
        //        LookupFactVMethod = value?.Name ?? "";
        //    }
        //}

        public LookupItem SelectedFactVMethod
        {
            get => FactVMethodsLookup?.FirstOrDefault(x => x.Id == FactVMethod);
            set
            {
                    FactVMethod = (short)value?.Id;
                LookupFactVMethod = value?.Name ?? "";
            }
        }

        //public LookupItem SelectedFactWMethod
        //{
        //    get => FactWMethodsLookup.FirstOrDefault(x => x.Id == (FactWMethod ?? 0));
        //    set
        //    {
        //        if (value != null)
        //            FactWMethod = (short)value.Id;
        //        LookupFactWMethod = value?.Name ?? "";
        //    }
        //}

        public LookupItem SelectedFactWMethod
        {
            get => FactWMethodsLookup?.FirstOrDefault(x => x.Id == FactWMethod);
            set
            { 
                    FactWMethod = (short)value?.Id;
                LookupFactWMethod = value?.Name ?? "";
            }
        }



        //public LookupItem SelectedDirection
        //{
        //    get => DirectionsLookup.FirstOrDefault(x => x.Id == (Direction ?? 0));
        //    set
        //    {
        //        if (value != null)
        //            Direction = (short)value.Id;
        //        LookupDirection = value?.Name ?? "";
        //    }
        //}

        public LookupItem SelectedDirection
        {
            get => DirectionsLookup?.FirstOrDefault(x => x.Id == Direction);
            set
            { 
                    Direction = (short)value?.Id;
                LookupDirection = value?.Name ?? "";
            }
        }

        //public LookupItem SelectedMachineType
        //{
        //    get => MachineTypesLookup.FirstOrDefault(x => x.Id == (MachineType ?? 0));
        //    set
        //    {
        //        if (value != null)
        //            MachineType = (short)value.Id;
        //        LookupMachineType = value?.Name ?? "";
        //    }
        //}

        public LookupItem SelectedMachineType
        {
            get => MachineTypesLookup?.FirstOrDefault(x => x.Id == MachineType);
            set
            { 
                    MachineType = (short)value?.Id;
                LookupMachineType = value?.Name ?? "";
            }
        }

        //public LookupItem SelectedCtrlType
        //{
        //    get => CtrlTypesLookup.FirstOrDefault(x => x.Id == (CtrlType ?? 0));
        //    set
        //    {
        //        if (value != null)
        //            CtrlType = (short)value.Id;
        //        LookupCtrlType = value?.Name ?? "";
        //    }
        //}


        public LookupItem SelectedCtrlType
        {
            get => CtrlTypesLookup?.FirstOrDefault(x => x.Id == CtrlType);
            set
            {
                    CtrlType = (short)value?.Id;
                LookupCtrlType = value?.Name ?? "";
            }
        }

        //public LookupItem SelectedUpDownFill
        //{
        //    get => UpDownFillsLookup.FirstOrDefault(x => x.Id == (UpDownFill ?? 0));
        //    set
        //    {
        //        if (value != null)
        //            UpDownFill = (short)value.Id;
        //        LookupUpDownFill = value?.Name ?? "";
        //    }
        //}


        public LookupItem SelectedUpDownFill
        {
            get => UpDownFillsLookup?.FirstOrDefault(x => x.Id == UpDownFill);
            set
            {
                    UpDownFill = (short)value?.Id;
                LookupUpDownFill = value?.Name ?? "";
            }
        }

        //public LookupItem SelectedUserTypedTemperature
        //{
        //    get => UserTypedTemperaturesLookup.FirstOrDefault(x => x.Id == (UserTypedTemperature == true ? 1 : 0));
        //    set
        //    {
        //        if (value != null)
        //            UserTypedTemperature = value.Id == 1;
        //        LookupUserTypedTemperature = value?.Name ?? "";
        //    }
        //}

        public LookupItem SelectedUserTypedTemperature
        {
            get => UserTypedTemperaturesLookup?
                       .FirstOrDefault(x =>
                           (UserTypedTemperature == true && x.Id == -1) ||
                           (UserTypedTemperature == false && x.Id == 0));

            set
            {
                if (value == null)
                {
                    UserTypedTemperature = null;
                    LookupUserTypedTemperature = "";
                }
                else
                {
                    // маппим обратно
                    UserTypedTemperature = value.Id == -1;
                    LookupUserTypedTemperature = value.Name;
                }
            }
        }

        //public LookupItem SelectedStartReversed
        //{
        //    get => StartReversedsLookup.FirstOrDefault(x => x.Id == (StartReversed ?? 0));
        //    set
        //    {
        //        if (value != null)
        //            StartReversed = (short)value.Id;
        //        LookupStartReversed = value?.Name ?? "";
        //    }
        //}

        public LookupItem SelectedStartReversed
        {
            get => StartReversedsLookup?.FirstOrDefault(x => x.Id == StartReversed);
            set
            { 
                    StartReversed = (short)value?.Id;
                LookupStartReversed = value?.Name ?? "";
            }
        }

        /// <summary>
        /// Adds or updates an OPC tag in the collection
        /// </summary>
        /// <param name="tagName">The name of the OPC tag</param>
        /// <param name="tagModel">The OPC tag model</param>
        public void AddOpcTag(string tagName, OpcTagModel tagModel)
        {
            if (string.IsNullOrEmpty(tagName)) return;

            tagModel.TagName = tagName;
            OpcTags[tagName] = tagModel;
        }

        /// <summary>
        /// Gets an OPC tag by name
        /// </summary>
        /// <param name="tagName">The name of the OPC tag</param>
        /// <returns>The OPC tag model or null if not found</returns>
        public OpcTagModel? GetOpcTag(string tagName)
        {
            return OpcTags.TryGetValue(tagName, out var tag) ? tag : null;
        }

        /// <summary>
        /// Registers all OPC tags with the OPC service
        /// </summary>
        /// <param name="opcService">The OPC service to register tags with</param>
        public void RegisterAllOpcTags(IOpcService opcService)
        {
            Serilog.Log.Information($"Registering OPC tags for Post {Post} (Id: {Id})");
            if (!string.IsNullOrEmpty(VolumeTotalizer?.TagName))
            {
                Serilog.Log.Information($"Registering VolumeTotalizer tag: {VolumeTotalizer.TagName} with value: {VolumeTotalizer.Value ?? "NULL"}");
                opcService.RegisterTag(VolumeTotalizer);
            }
            else
            {
                Serilog.Log.Warning($"VolumeTotalizer tag name is NULL or empty for Post {Post}");
            }
            foreach (var tag in OpcTags.Values)
            {
                if (!string.IsNullOrEmpty(tag?.TagName))
                {
                    Serilog.Log.Information($"Registering tag: {tag.TagName} with value: {tag.Value ?? "NULL"}");
                    opcService.RegisterTag(tag);
                }
                else
                {
                    Serilog.Log.Warning($"Found tag with NULL or empty name in OpcTags collection for Post {Post}");
                }
            }

            Serilog.Log.Information($"Completed registering OPC tags for Post {Post} - Total tags: {OpcTags.Count + (string.IsNullOrEmpty(VolumeTotalizer?.TagName) ? 0 : 1)}");
        }

        /// <summary>
        /// Gets all OPC tags for debugging purposes
        /// </summary>
        /// <returns>A list of all OPC tag names</returns>
        public List<string> GetAllOpcTagNames()
        {
            var tagNames = new List<string>();

            if (!string.IsNullOrEmpty(VolumeTotalizer?.TagName))
            {
                tagNames.Add(VolumeTotalizer.TagName);
            }

            foreach (var tag in OpcTags.Values)
            {
                if (!string.IsNullOrEmpty(tag?.TagName))
                {
                    tagNames.Add(tag.TagName);
                }
            }

            return tagNames;
        }

        /// <summary>
        /// Initializes common OPC tags for this post based on its properties
        /// </summary>
        /// <param name="postNumber">The post number to use for tag names (e.g., 1, 2, etc.)</param>
        public void InitializeCommonOpcTags(int postNumber)
        {
            AddOpcTag($"Configuration.Группа.Prompribor.Post{postNumber}.Temperature", new OpcTagModel { Value = "20.0" });
            AddOpcTag($"Configuration.Группа.Prompribor.Post{postNumber}.Density", new OpcTagModel { Value = "0.850" });
            AddOpcTag($"Configuration.Группа.Prompribor.Post{postNumber}.Pressure", new OpcTagModel { Value = "1.2" });
            AddOpcTag($"Configuration.Группа.Prompribor.Post{postNumber}.Level", new OpcTagModel { Value = "85.5" });
        }

        /// <summary>
        /// Loads OPC tags from menu.json and registers them for this post
        /// </summary>
        /// <param name="postNumber">The post number to use for tag names</param>
        public async Task LoadOpcTagsFromMenuAsync(int postNumber)
        {
            try
            {
                var jsonFileName = "menu.json";
                var jsonFilePath = System.IO.Path.Combine(AppContext.BaseDirectory, jsonFileName);

                if (!System.IO.File.Exists(jsonFilePath))
                {
                    Serilog.Log.Warning($"Menu file not found at path: {jsonFilePath}");
                    return;
                }

                var jsonContent = await System.IO.File.ReadAllTextAsync(jsonFilePath);
                var menuItems = System.Text.Json.JsonSerializer.Deserialize<List<MenuItemModel>>(jsonContent, new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (menuItems != null)
                {
                    foreach (var menuItem in menuItems)
                    {
                        await ProcessMenuItemAsync(menuItem, postNumber);
                    }
                }
            }
            catch (Exception ex)
            {
                Serilog.Log.Error(ex, "Error loading OPC tags from menu.json");
            }
        }

        /// <summary>
        /// Recursively processes menu items to extract OPC tags
        /// </summary>
        /// <param name="menuItem">The menu item to process</param>
        /// <param name="postNumber">The post number to use for tag names</param>
        private async Task ProcessMenuItemAsync(MenuItemModel menuItem, int postNumber)
        {
            if (!string.IsNullOrEmpty(menuItem.TagName))
            {
                var fullTagName = $"Configuration.Группа.Prompribor.Post{postNumber}.{menuItem.TagName}";
                AddOpcTag(fullTagName, new OpcTagModel { Value = "0" });
            }

            // Process child items if they exist
            if (menuItem.Items != null)
            {
                foreach (var subItem in menuItem.Items)
                {
                    await ProcessMenuItemAsync(subItem, postNumber);
                }
            }
        }
    }
}
