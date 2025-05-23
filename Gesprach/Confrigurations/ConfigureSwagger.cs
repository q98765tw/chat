using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection;
using Unchase.Swashbuckle.AspNetCore.Extensions.Extensions;
using Unchase.Swashbuckle.AspNetCore.Extensions.Options;

namespace Gesprach.Confrigurations
{
    public static class ConfigureSwagger
    {
        private const string Version = "v1";

        private static readonly string DocsDescription =
@$"

## 時間格式

時間欄位格式為 unix timestamp (milliseconds), 顯示為 ISO 8601 字串 yyyy-MM-dd<font color=""red"">T</font>HH:mm:ss.fff<font color=""red"">Z</font>

## 返回 code

請參考 `ResponseCode` 列舉

## 參數正則表達式

如果該參數有正則表達式規則, 請參照 `swagger.json`

";

        public static IServiceCollection AddCustomSwaggerGen(this IServiceCollection services)
        {
            services.AddSwaggerGen(options =>
            {
                // 基本資訊
                options.SwaggerDoc(SwaggerConst.GesprachDocs, new OpenApiInfo
                {
                    Version = Version,
                    Title = Assembly.GetExecutingAssembly().GetName().Name + " v1",
                    Description = DocsDescription,
                });
                options.SwaggerDoc(SwaggerConst.WebPage, new OpenApiInfo
                {
                    Version = Version,
                    Title = Assembly.GetExecutingAssembly().GetName().Name + " v1 for web",
                    Description = DocsDescription,
                });
                // 安全方案
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer"
                });

                // 安全驗證機制 <== 使用上面的安全方案
                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        new string[] { }
                    }
                });

                string xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                string xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                options.IncludeXmlComments(xmlPath);

                string dataXmlFile = "HuaPeng.Data.xml";
                string dataXmlPath = Path.Combine(AppContext.BaseDirectory, dataXmlFile);
                if (File.Exists(dataXmlPath))
                {
                    options.IncludeXmlComments(dataXmlPath);
                }

                string commonXmlFile = "HuaPeng.Common.xml";
                string commonXmlPath = Path.Combine(AppContext.BaseDirectory, commonXmlFile);
                if (File.Exists(commonXmlPath))
                {
                    options.IncludeXmlComments(commonXmlPath);
                }

                // 列舉值顯示 XML 註釋
                options.AddEnumsWithValuesFixFilters(o =>
                {
                    o.ApplySchemaFilter = true;
                    o.ApplyParameterFilter = true;
                    o.ApplyDocumentFilter = true;
                    o.IncludeDescriptions = true;
                    o.IncludeXEnumRemarks = true;
                    o.DescriptionSource = DescriptionSources.DescriptionAttributesThenXmlComments;
                    o.IncludeXmlCommentsFrom(xmlPath);
                    o.IncludeXmlCommentsFrom(dataXmlPath);
                    o.IncludeXmlCommentsFrom(commonXmlPath);
                });

                // 自訂 SchemaId ==> 完整顯示命名空間加上類別名稱
                options.CustomSchemaIds(type => type.ToString());

                // 移除範例值
                options.OperationFilter<RemoveExampleValueOperationFilter>();

            }).AddSwaggerGenNewtonsoftSupport();


            return services;
        }
    }

    public static class SwaggerConst
    {
        public const string GesprachDocs = "Gesprach";
        public const string WebPage = "WebPage";
    }

    public class RemoveExampleValueOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var schema = operation.RequestBody?.Content?.FirstOrDefault().Value?.Schema;

            if (schema != null)
            {
                foreach (var property in schema.Properties)
                {
                    // 判斷屬性是否為陣列型別
                    if (property.Value.Type == "array")
                    {
                        property.Value.Items.Example = new OpenApiString("");
                    }
                    else
                    {
                        property.Value.Example = new OpenApiString("");
                    }
                }
            }
        }
    }
}
