using System.Text.Json;
using Npgsql;
using Conflumix.Api;

internal static class ReviewProjectionChecks
{
    static Guid Id(int n)=>Guid.Parse($"00000000-0000-0000-0000-{n:000000000000}");
    static string U(int n)=>$"'{Id(n)}'::uuid";
    const string At="'2026-12-18T10:00:00Z'::timestamptz";
    public static async Task Run(NpgsqlConnection connection,NpgsqlTransaction transaction,Action<bool,string> check)
    {
        // Virtual relations only: no fixture INSERT, operational mutation or real participant lookup.
        var fixtures=$$"""
            WITH people(user_id,display_name,public_profile_enabled) AS (VALUES
              ({{U(1)}},'Private Publisher',false),({{U(2)}},'Private Solver',false),({{U(3)}},'Unrelated account',false),
              ({{U(4)}},'Private Buyer',false),({{U(5)}},'Seller Display',false),({{U(6)}},'Public Buyer',true)),
            user_profile_fixture AS (SELECT user_id,display_name FROM people),
            user_setting_fixture AS (SELECT user_id,public_profile_enabled FROM people),
            task_fixture(id,title,owner_user_id,status) AS (VALUES
              ({{U(11)}},'Actual completed task',{{U(1)}},'completed'),({{U(12)}},'Moderated task',{{U(1)}},'completed'),
              ({{U(13)}},'Eligible task',{{U(1)}},'completed'),({{U(14)}},'Unfinished task',{{U(1)}},'active'),
              ({{U(15)}},'Unrelated feedback task',{{U(1)}},'completed')),
            task_assignment_fixture(id,task_id,proposal_id,owner_user_id,solver_user_id,status,ended_at) AS (VALUES
              {{string.Join(",",Enumerable.Range(1,5).Select(n=>$"({U(100+n)},{U(10+n)},{U(110+n)},{U(1)},{U(2)},'{(n==4?"active":"completed")}',{At})"))}}),
            task_proposal_fixture(id,task_id,solver_user_id,status) AS (VALUES
              {{string.Join(",",Enumerable.Range(1,5).Select(n=>$"({U(110+n)},{U(10+n)},{U(2)},'accepted')"))}}),
            seller_profile_fixture(id,user_id) AS (VALUES ({{U(51)}},{{U(5)}})),
            store_fixture(id,name,mode) AS (VALUES ({{U(61)}},'Public RELAY Store','reuse')),
            sales_order_fixture(id,buyer_user_id,seller_profile_id,store_name_snapshot,status,completed_at,payment_method,payment_state) AS (VALUES
              ({{U(21)}},{{U(4)}},{{U(51)}},'TROVE Order Store','completed',{{At}},'cod','not_collected'),
              ({{U(22)}},{{U(4)}},{{U(51)}},'TROVE Pending Store','completed',{{At}},'cod','not_collected'),
              ({{U(25)}},{{U(6)}},{{U(51)}},'TROVE Order Store','completed',{{At}},'cod','not_collected')),
            sales_order_item_fixture(id,order_id,title_snapshot,listing_id) AS (VALUES
              ({{U(31)}},{{U(21)}},'Purchased TROVE product',{{U(71)}}),
              ({{U(32)}},{{U(22)}},'Pending TROVE product',{{U(72)}}),
              ({{U(35)}},{{U(25)}},'Public buyer product',{{U(75)}})),
            shipment_fixture(order_id,status) AS (VALUES ({{U(21)}},'delivered'),({{U(22)}},'delivered'),({{U(25)}},'delivered')),
            reuse_listing_fixture(id,title,seller_profile_id) AS (VALUES
              ({{U(41)}},'Current RELAY listing title',{{U(51)}}),({{U(42)}},'Pending RELAY product',{{U(51)}})),
            reuse_transaction_fixture(id,title_snapshot,listing_id,store_id,buyer_user_id,seller_user_id,status,completed_at) AS (VALUES
              ({{U(23)}},'Purchased RELAY product',{{U(41)}},{{U(61)}},{{U(4)}},{{U(5)}},'completed',{{At}}),
              ({{U(24)}},'Pending RELAY snapshot',{{U(42)}},{{U(61)}},{{U(4)}},{{U(5)}},'completed',{{At}})),
            review_fixture(id,mode,rating,comment,status,created_at,author_user_id,subject_user_id,task_id,sales_order_id,order_item_id,reuse_transaction_id) AS (VALUES
              ({{U(301)}},'forge',4::smallint,'Actual publisher text','published',{{At}},{{U(1)}},{{U(2)}},{{U(11)}},NULL::uuid,NULL::uuid,NULL::uuid),
              ({{U(302)}},'forge',5::smallint,'Actual solver text','published',{{At}},{{U(2)}},{{U(1)}},{{U(11)}},NULL::uuid,NULL::uuid,NULL::uuid),
              ({{U(303)}},'forge',2::smallint,'Unpublished text','pending',{{At}},{{U(1)}},{{U(2)}},{{U(12)}},NULL::uuid,NULL::uuid,NULL::uuid),
              ({{U(304)}},'forge',3::smallint,'Unfinished text','published',{{At}},{{U(1)}},{{U(2)}},{{U(14)}},NULL::uuid,NULL::uuid,NULL::uuid),
              ({{U(305)}},'forge',1::smallint,'Invalid participant','published',{{At}},{{U(3)}},{{U(2)}},{{U(15)}},NULL::uuid,NULL::uuid,NULL::uuid),
              ({{U(321)}},'trove',4::smallint,'Product feedback','published',{{At}},{{U(4)}},{{U(5)}},NULL::uuid,{{U(21)}},{{U(31)}},NULL::uuid),
              ({{U(325)}},'trove',5::smallint,NULL::text,'published',{{At}},{{U(6)}},{{U(5)}},NULL::uuid,{{U(25)}},{{U(35)}},NULL::uuid),
              ({{U(331)}},'reuse',4::smallint,'Professional purchase feedback','published',{{At}},{{U(4)}},{{U(5)}},NULL::uuid,NULL::uuid,NULL::uuid,{{U(23)}}))
            """;
        var tables=new[]{"review","task_assignment","task_proposal","task","user_profile","user_setting","sales_order_item","sales_order","seller_profile","reuse_transaction","reuse_listing","store","shipment"};
        async Task<JsonElement[]> Read(string source,int actor)
        {
            foreach(var table in tables.OrderByDescending(t=>t.Length))source=source.Replace("app."+table,table+"_fixture",StringComparison.Ordinal);
            check(!source.Contains("app.",StringComparison.Ordinal),"Review fixture shadows every operational relation");
            await using var q=new NpgsqlCommand(fixtures+" SELECT coalesce(jsonb_agg(to_jsonb(result)),'[]'::jsonb)::text FROM ("+source+") result",connection,transaction);
            q.Parameters.AddWithValue("actor",Id(actor));
            using var json=JsonDocument.Parse((string)(await q.ExecuteScalarAsync())!);
            return json.RootElement.EnumerateArray().Select(r=>r.Clone()).ToArray();
        }
        static string? Text(JsonElement row,string key)=>row.GetProperty(key).ValueKind==JsonValueKind.Null?null:row.GetProperty(key).GetString();
        JsonElement Find(JsonElement[] rows,int id)=>rows.Single(r=>Text(r,"id")==Id(id).ToString());
        var publisher=await Read(AccountReviewReadModels.Reviews,1);
        var given=Find(publisher,301);var received=Find(publisher,302);
        check(Text(given,"author_role")=="publisher"&&Text(given,"recipient_role")=="solver"&&Text(given,"direction")=="submitted","FORGE publisher-given relationship comes from assignment");
        check(Text(received,"author_role")=="solver"&&Text(received,"recipient_role")=="publisher"&&Text(received,"direction")=="received","FORGE publisher-received relationship comes from assignment");
        check(Text(given,"recipient_name")=="Private Solver"&&Text(received,"author_name")=="Private Solver","Authorized FORGE counterparty display names survive public-profile opt-out");
        check(Text(given,"title")=="Actual completed task"&&Text(given,"comment")=="Actual publisher text"&&given.GetProperty("rating").GetInt32()==4,"FORGE actual task, text and rating preserved");
        check(publisher.Any(r=>Text(r,"id")==Id(303).ToString()),"Author retains own unpublished feedback");
        var solver=await Read(AccountReviewReadModels.Reviews,2);
        check(Text(Find(solver,302),"recipient_role")=="publisher"&&Text(Find(solver,302),"direction")=="submitted","FORGE solver-given relationship");
        check(Text(Find(solver,301),"author_role")=="publisher"&&Text(Find(solver,301),"direction")=="received","FORGE solver-received relationship");
        check(!solver.Any(r=>Text(r,"id")==Id(303).ToString()),"Recipient cannot read unpublished rating/comment");
        check(!publisher.Any(r=>Text(r,"id")==Id(304).ToString())&&!solver.Any(r=>Text(r,"id")==Id(305).ToString()),"Incomplete tasks and invalid participant pairs stay excluded");
        check((await Read(AccountReviewReadModels.Reviews,3)).Length==0,"Unrelated account gets no review metadata");
        var buyer=await Read(AccountReviewReadModels.Reviews,4);var trove=Find(buyer,321);var relay=Find(buyer,331);
        check(Text(trove,"title")=="Purchased TROVE product"&&Text(trove,"author_role")=="buyer"&&Text(trove,"recipient_role")=="seller"&&Text(trove,"recipient_name")=="TROVE Order Store","TROVE uses purchased product and actual buyer/seller relationship");
        check(Text(relay,"title")=="Purchased RELAY product"&&Text(relay,"recipient_name")=="Public RELAY Store"&&Text(relay,"author_role")=="buyer","Professional RELAY preserves purchase snapshot and seller identity");
        var seller=await Read(AccountReviewReadModels.Reviews,5);
        check(Text(Find(seller,321),"author_name") is null&&Text(Find(seller,331),"author_name") is null,"TROVE and RELAY retain private buyer-name masking");
        check(Text(Find(seller,325),"author_name")=="Public Buyer","Authorized public buyer display name remains available");
        var pendingPublisher=await Read(AccountReviewReadModels.Pending,1);var pendingSolver=await Read(AccountReviewReadModels.Pending,2);
        var pp=pendingPublisher.Single(r=>Text(r,"id")=="forge:"+Id(103));var ps=pendingSolver.Single(r=>Text(r,"id")=="forge:"+Id(103));
        check(Text(pp,"recipient_role")=="solver"&&Text(pp,"recipient_name")=="Private Solver"&&pp.GetProperty("required").GetBoolean(),"Publisher pending feedback preserves mandatory solver-review workflow");
        check(Text(ps,"recipient_role")=="publisher"&&Text(ps,"recipient_name")=="Private Publisher"&&!ps.GetProperty("required").GetBoolean(),"Solver pending feedback preserves optional publisher-review workflow");
        check(pp.GetProperty("rating").ValueKind==JsonValueKind.Null&&Text(pp,"comment") is null,"Pending eligibility never fabricates a rating or comment");
        var pendingBuyer=await Read(AccountReviewReadModels.Pending,4);
        check(Text(pendingBuyer.Single(r=>Text(r,"mode")=="reuse"),"title")=="Pending RELAY snapshot","Pending professional RELAY uses the persisted purchase title snapshot");
        check(pendingBuyer.Any(r=>Text(r,"mode")=="trove"&&Text(r,"recipient_role")=="seller")&&pendingBuyer.Any(r=>Text(r,"mode")=="reuse"&&Text(r,"recipient_role")=="seller"),"Existing TROVE/professional RELAY pending eligibility retained");
    }
}
