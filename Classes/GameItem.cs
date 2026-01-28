using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace TrimuiManagementTool.Classes
{
    public class GameItem
    {
        // O TrimUI usa "label" para o nome que aparece na tela
        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        // Caminho relativo da ROM
        [JsonPropertyName("rompath")]
        public string RomPath { get; set; } = string.Empty;

        // Caminho da imagem da capa
        [JsonPropertyName("imgpath")]
        public string ImgPath { get; set; } = string.Empty;

        // Propriedade extra para facilitar a visualização apenas do nome do arquivo
        public string FileName => System.IO.Path.GetFileName(RomPath);
        // Propriedade para obter apenas o nome da imagem
        public string ImageName => System.IO.Path.GetFileName(ImgPath);
    }
}
