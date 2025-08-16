var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IProductService, InMemoryProductService>();

var app = builder.Build();

app.UseStaticFiles();

app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    if (path.StartsWithSegments("/login") || path == "/" || path == "/login.html")
    {
        await next();
        return;
    }

    if (!context.Request.Cookies.ContainsKey("auth_user"))
    {
        context.Response.Redirect("/login.html");
        return;
    }

    await next();
});


app.Run(async (context) =>
{
    var productService = context.RequestServices.GetRequiredService<IProductService>();
    var path = context.Request.Path;
    var method = context.Request.Method;

    if (path == "/login" && method == "POST")
    {
        var form = await context.Request.ReadFormAsync();
        if (form["username"] == "admin" && form["password"] == "12345")
        {
            context.Response.Cookies.Append("auth_user", "admin");
            context.Response.Redirect("/products");
        } else {
            context.Response.Redirect("/login.html?error=1");
        }
        return;
    }
    if (path == "/logout" && method == "POST")
    {
        context.Response.Cookies.Delete("auth_user");
        context.Response.Redirect("/");
        return;
    }

    if (path == "/products" && method == "GET")
    {
        var html = await File.ReadAllTextAsync("wwwroot/products.html");
        var allProducts = await productService.GetAllProductsAsync();
        var productRows = string.Join("", allProducts.Select(p =>
            $@"<tr>
                <td>{p.Id}</td>
                <td><img src='{p.ImagePath ?? "/uploads/placeholder.png"}' alt='{p.Name}' width='50'/></td>
                <td>{p.Name}</td>
                <td>{p.Price:C}</td>
                <td>
                    <a href='/products/edit/{p.Id}'>Редагувати</a> |
                    <form action='/products/delete/{p.Id}' method='post' style='display:inline;' onsubmit='return confirm(""Ви впевнені?"");'>
                        <button type='submit'>Видалити</button>
                    </form>
                </td>
            </tr>"));

        var responseHtml = html.Replace("{{productRows}}", productRows);
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.WriteAsync(responseHtml);
        return;
    }

    if (path == "/products/add" && method == "POST")
    {
        var form = await context.Request.ReadFormAsync();
        if (string.IsNullOrWhiteSpace(form["name"]) || !decimal.TryParse(form["price"], out var price))
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsync("Назва та коректна ціна є обов'язковими.");
            return;
        }

        var newProduct = new Product
        {
            Name = form["name"]!,
            Description = form["description"],
            Price = price
        };

        await productService.CreateProductAsync(newProduct, form.Files.GetFile("image"));
        context.Response.Redirect("/products");
        return;
    }

    if (path.StartsWithSegments("/products/edit") && method == "GET" && int.TryParse(path.Value.Split('/').Last(), out int editId))
    {
        var product = await productService.GetProductByIdAsync(editId);
        if (product != null)
        {
            var html = await File.ReadAllTextAsync("wwwroot/edit-product.html");
            html = html.Replace("{{id}}", product.Id.ToString())
                        .Replace("{{name}}", product.Name)
                        .Replace("{{description}}", product.Description)
                        .Replace("{{price}}", product.Price.ToString("F2"));
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.WriteAsync(html);
            return;
        }
    }

    if (path.StartsWithSegments("/products/edit") && method == "POST" && int.TryParse(path.Value.Split('/').Last(), out int updateId))
    {
        var form = await context.Request.ReadFormAsync();
        var product = await productService.GetProductByIdAsync(updateId);
        if (product != null && decimal.TryParse(form["price"], out var price))
        {
            product.Name = form["name"]!;
            product.Description = form["description"];
            product.Price = price;
            await productService.UpdateProductAsync(product);
        }
        context.Response.Redirect("/products");
        return;
    }

    if (path.StartsWithSegments("/products/delete") && method == "POST" && int.TryParse(path.Value.Split('/').Last(), out int deleteId))
    {
        await productService.DeleteProductAsync(deleteId);
        context.Response.Redirect("/products");
        return;
    }

    context.Response.Redirect("/index.html");
});


app.Run();
