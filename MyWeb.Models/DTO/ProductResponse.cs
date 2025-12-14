using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace MyWeb.Models.DTO
{
	public class ProductResponse
	{
		[JsonProperty("san pham goi y")]
		public List<string> SanPhamGoiY { get; set; }
	}
}
