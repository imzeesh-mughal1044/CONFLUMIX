using Npgsql;
using NpgsqlTypes;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using Conflumix.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Headers;

var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Conflumix");
if (string.IsNullOrWhiteSpace(connectionString)) throw new InvalidOperationException("Database configuration is unavailable.");

var stage = "connect";
await using var connection = new NpgsqlConnection(connectionString);
try
{
    await connection.OpenAsync();
    await using var tx = await connection.BeginTransactionAsync();
    stage = "resolve owner";
    await using var owner = new NpgsqlCommand("""
        select s.id,t.id,c.id,d.id,u.auth_user_id,u.email,u.id from app.seller_profile s
        join app.app_user u on u.id=s.user_id and u.auth_user_id is not null
        join app.seller_participation p on p.seller_profile_id=s.id and p.mode='trove' and p.status='active'
        join app.store t on t.seller_profile_id=s.id and t.mode='trove' and t.status='active'
        join app.seller_category_configuration cfg on cfg.seller_profile_id=s.id and cfg.store_id=t.id and cfg.completed_at is not null
        join app.seller_category_selection choice on choice.configuration_id=cfg.id
        join ref.category c on c.id=choice.category_id and c.name='Smartphones'
        join app.seller_custom_attribute_definition d on d.configuration_id=cfg.id and d.category_id=c.id and d.label='Release'
        limit 1;
        """, connection, tx);
    Guid seller, store, category, attribute, authUser, account;
    string email;
    await using (var reader = await owner.ExecuteReaderAsync())
    {
        if (!await reader.ReadAsync()) throw new InvalidOperationException("No configured test seller/category was found.");
        seller = reader.GetGuid(0); store = reader.GetGuid(1); category = reader.GetGuid(2); attribute = reader.GetGuid(3);
        authUser = reader.GetGuid(4); email = reader.GetString(5);
        account = reader.GetGuid(6);
    }

    var id = Guid.NewGuid();
    stage = "insert draft";
    await using var insert = new NpgsqlCommand("""
        insert into app.product_listing(id,store_id,seller_profile_id,section_id,category_id,custom_category_id,title,slug,description,price,sku,stock_quantity,attributes,delivery_terms,cancellation_terms,return_terms)
        values(@id,@store,@seller,null,@category,null,'Rollback smoke product',@slug,'A temporary rollback-only product listing.',100,null,1,'{}','Delivery','Cancellation','Returns');
        """, connection, tx);
    insert.Parameters.AddWithValue("id", id);
    insert.Parameters.AddWithValue("store", store);
    insert.Parameters.AddWithValue("seller", seller);
    insert.Parameters.AddWithValue("category", category);
    insert.Parameters.AddWithValue("slug", $"rollback-smoke-{id:N}");
    await insert.ExecuteNonQueryAsync();

    stage = "validate attribute";
    await using var validate = new NpgsqlCommand("""
        with definition as (
          select d.id standard_id,null::uuid custom_id,d.key,d.label,d.data_type,d.unit,d.allowed_values from ref.category_attribute_definition d join ref.category c on c.id=@category where @standard is not null and d.id=@standard and d.is_active and d.category_id in(c.id,c.parent_id)
          union all
          select null,d.id,d.key,d.label,d.data_type,d.unit,d.allowed_values from app.seller_custom_attribute_definition d join app.seller_category_configuration c on c.id=d.configuration_id where @custom is not null and d.id=@custom and d.is_active and c.seller_profile_id=@seller and c.store_id=@store and ((@category is not null and d.category_id=@category) or (@custom_category is not null and d.custom_category_id=@custom_category))
        )
        select standard_id,custom_id,key,label,data_type,unit from definition
        where ((data_type in('text','single_choice') and jsonb_typeof(@value)='string') or (data_type='number' and jsonb_typeof(@value)='number') or (data_type='boolean' and jsonb_typeof(@value)='boolean') or (data_type='multi_choice' and jsonb_typeof(@value)='array'))
          and (allowed_values is null or (data_type='single_choice' and allowed_values ? (@value #>> '{}')) or (data_type='multi_choice' and not exists(select 1 from jsonb_array_elements_text(@value) as option(value) where not(allowed_values ? option.value))));
        """, connection, tx);
    validate.Parameters.Add("standard", NpgsqlDbType.Uuid).Value = DBNull.Value;
    validate.Parameters.AddWithValue("custom", attribute);
    validate.Parameters.AddWithValue("category", category);
    validate.Parameters.Add("custom_category", NpgsqlDbType.Uuid).Value = DBNull.Value;
    validate.Parameters.AddWithValue("seller", seller);
    validate.Parameters.AddWithValue("store", store);
    validate.Parameters.AddWithValue("value", NpgsqlDbType.Jsonb, "\"2019\"");
    await using (var reader = await validate.ExecuteReaderAsync())
    {
        if (!await reader.ReadAsync()) throw new InvalidOperationException("Configured Release attribute was rejected.");
    }

    stage = "insert attribute";
    await using var writeAttribute = new NpgsqlCommand("""
        insert into app.product_attribute_value(listing_id,custom_attribute_id,value,definition_key,definition_label,definition_type)
        values(@listing,@attribute,@value,'release','Release','text');
        """, connection, tx);
    writeAttribute.Parameters.AddWithValue("listing", id);
    writeAttribute.Parameters.AddWithValue("attribute", attribute);
    writeAttribute.Parameters.AddWithValue("value", NpgsqlDbType.Jsonb, "\"2019\"");
    await writeAttribute.ExecuteNonQueryAsync();

    stage = "read draft";
    await using var read = new NpgsqlCommand("select id,created_at,updated_at from app.product_listing where id=@id and seller_profile_id=@seller and store_id=@store;", connection, tx);
    read.Parameters.AddWithValue("id", id); read.Parameters.AddWithValue("seller", seller); read.Parameters.AddWithValue("store", store);
    await using (var reader = await read.ExecuteReaderAsync())
    {
        if (!await reader.ReadAsync()) throw new InvalidOperationException("New draft could not be read.");
        _ = reader.GetDateTime(1); _ = reader.GetDateTime(2);
    }

    await tx.RollbackAsync();
    Console.WriteLine("Restricted-role draft, attribute and read transaction passed; rolled back.");

    stage = "invoke product create endpoint";
    var testId = Guid.NewGuid();
    await using var dataSource = new NpgsqlDataSourceBuilder(connectionString).Build();
    var databaseType = typeof(ProfileStore).Assembly.GetType("ConflumixDatabase")
        ?? throw new InvalidOperationException("API database type was not found.");
    var database = Activator.CreateInstance(databaseType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
        null, [dataSource], null) ?? throw new InvalidOperationException("API database could not be constructed.");
    var claims = new ClaimsPrincipal(new ClaimsIdentity([
        new Claim("sub", authUser.ToString()), new Claim("email", email), new Claim("name", "CONFLUMIX smoke test")
    ], "smoke"));
    using var json = JsonDocument.Parse("\"2019\"");
    var providedAttributes = new List<TroveProductEndpoints.ProductAttributeWriteRequest>();
    await using (var definitions = new NpgsqlCommand("""
        select d.id from ref.category_attribute_definition d
        join ref.category c on c.id=@category
        where d.category_id in(c.id,c.parent_id) and d.is_active;
        """, connection))
    {
        definitions.Parameters.AddWithValue("category", category);
        await using var reader = await definitions.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            providedAttributes.Add(new(reader.GetGuid(0), null, json.RootElement.Clone()));
    }
    providedAttributes.Add(new(null, attribute, json.RootElement.Clone()));
    var request = new TroveProductEndpoints.ProductWriteRequest(testId, "Rollback endpoint product",
        "A temporary product used to test the endpoint.", 100m, 1, null, null, category, null,
        "Delivery", "Cancellation", "Returns", 1,
        providedAttributes.ToArray());
    var objectPath = $"{authUser:D}/{Guid.NewGuid():D}.jpg";
    try
    {
        var method = typeof(TroveProductEndpoints).GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Product create endpoint was not found.");
        var result = await (Task<IResult>)method.Invoke(null, [request, claims, new ProfileStore(dataSource), database, CancellationToken.None])!;
        Console.WriteLine($"Product create endpoint result: {result.GetType().Name}.");

        stage = "attach image";
        var storageConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["Supabase:Url"] = "https://storage-smoke.invalid", ["Supabase:PublishableKey"] = "test-key" }).Build();
        using var http = new HttpClient(new FakeStorageHandler());
        var verifier = new SellerDocumentVerifier(http, storageConfig);
        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = "Bearer temporary-smoke-token";
        var attach = typeof(TroveProductEndpoints).GetMethod("AttachMedia", BindingFlags.Static | BindingFlags.NonPublic)!;
        var attached = await (Task<IResult>)attach.Invoke(null, [testId,
            new TroveProductEndpoints.ProductMediaRequest(objectPath, "smoke.jpg"), claims,
            new ProfileStore(dataSource), database, verifier, context, CancellationToken.None])!;
        Console.WriteLine($"Image attach endpoint result: {attached.GetType().Name}.");

        stage = "read attached image";
        await using var mediaQuery = new NpgsqlCommand("select id from app.product_media where listing_id=@listing;", connection);
        mediaQuery.Parameters.AddWithValue("listing", testId);
        var mediaId = (Guid)(await mediaQuery.ExecuteScalarAsync() ?? throw new InvalidOperationException("Media was not inserted."));

        stage = "reorder image";
        var reorder = typeof(TroveProductEndpoints).GetMethod("ReorderMedia", BindingFlags.Static | BindingFlags.NonPublic)!;
        var reordered = await (Task<IResult>)reorder.Invoke(null, [testId,
            new TroveProductEndpoints.ProductMediaOrderRequest([mediaId]), claims,
            new ProfileStore(dataSource), database, CancellationToken.None])!;
        Console.WriteLine($"Image reorder endpoint result: {reordered.GetType().Name}.");

        stage = "publish product";
        var publish = typeof(TroveProductEndpoints).GetMethod("Publish", BindingFlags.Static | BindingFlags.NonPublic)!;
        var published = await (Task<IResult>)publish.Invoke(null, [testId,
            new TroveProductEndpoints.PublishRequest(1), claims,
            new ProfileStore(dataSource), database, CancellationToken.None])!;
        Console.WriteLine($"Product publish endpoint result: {published.GetType().Name}.");
    }
    finally
    {
        await using var cleanup = new NpgsqlCommand("delete from app.product_listing where id=@id and seller_profile_id=@seller and title='Rollback endpoint product';", connection);
        cleanup.Parameters.AddWithValue("id", testId);
        cleanup.Parameters.AddWithValue("seller", seller);
        await cleanup.ExecuteNonQueryAsync();
        await using var assetCleanup = new NpgsqlCommand("delete from app.uploaded_asset where owner_user_id=@owner and bucket='product-media' and object_path=@path;", connection);
        assetCleanup.Parameters.AddWithValue("owner", account);
        assetCleanup.Parameters.AddWithValue("path", objectPath);
        await assetCleanup.ExecuteNonQueryAsync();
        Console.WriteLine("Endpoint smoke product cleanup completed.");
    }
}

catch (PostgresException error)
{
    Console.WriteLine($"FAILED at {stage}: PostgreSQL {error.SqlState}: {error.MessageText}");
    Environment.ExitCode = 1;
}

catch (Exception error)
{
    var cause = error is TargetInvocationException { InnerException: not null } ? error.InnerException : error;
    Console.WriteLine($"FAILED at {stage}: {cause.GetType().Name}: {cause.Message}");
    Console.WriteLine(cause.StackTrace?.Split(Environment.NewLine).Take(4).Aggregate((a,b) => a + Environment.NewLine + b));
    Environment.ExitCode = 1;
}

sealed class FakeStorageHandler : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new ByteArrayContent([0xff, 0xd8, 0xff, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00])
        };
        response.Content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        return Task.FromResult(response);
    }
}
