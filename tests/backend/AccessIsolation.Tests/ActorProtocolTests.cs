using System.Collections;
using System.Data;
using System.Data.Common;
using System.Security.Claims;
using Conflumix.Api;

// Recording ADO protocol only. This does not implement or prove PostgreSQL RLS,
// GUC reset, Npgsql pooling, SQL syntax, or database concurrency guarantees.
internal static class ActorProtocolTests
{
    public static async Task<int> RunAsync()
    {
        var checks=0;
        void Check(bool condition,string message) { if(!condition)throw new Exception(message);checks++; }
        ClaimsPrincipal Principal(Guid id)=>new(new ClaimsIdentity([new Claim("sub",id.ToString())],"validated-test"));
        async Task Reject(Func<Task> operation,Type expected)
        {
            try { await operation();throw new Exception("Expected rejection"); }
            catch(Exception ex) when(ex.GetType()==expected) { checks++; }
        }
        var subject=Guid.NewGuid();var actor=Guid.NewGuid();var p=Principal(subject);
        var c=new RecordingConnection(actor);
        await Reject(async()=>await DatabaseActorTransaction.RunAsync(c,new ClaimsPrincipal(),(_,_,_,_)=>Task.FromResult(0),default),typeof(UnauthorizedAccessException));
        Check(c.Opens==0,"Anonymous must not open connection");
        var duplicate=new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub",subject.ToString()),new Claim("sub",subject.ToString())],"test"));
        await Reject(async()=>await DatabaseActorTransaction.RunAsync(c,duplicate,(_,_,_,_)=>Task.FromResult(0),default),typeof(UnauthorizedAccessException));
        var result=await DatabaseActorTransaction.RunAsync(c,p,(connection,tx,id,ct)=>{
            Check(ReferenceEquals(connection,c)&&ReferenceEquals(tx,c.Current),"Same lease and transaction supplied");
            Check(id==actor,"Auth UUID resolves to internal user UUID");return Task.FromResult(7);
        },default);
        Check(result==7&&c.Commits==1&&c.Rollbacks==0&&c.State==ConnectionState.Closed,"Commit and close");
        Check(c.Commands.Count==2&&c.Commands.All(x=>x.Bound),"Every identity command bound to transaction");
        Check(c.Commands[0].Text.Contains("auth_user_id=@subject")&&Equals(c.Commands[0].Value,subject),"Subject parameterized");
        Check(c.Commands[1].Text=="SELECT set_config('conflumix.actor_id',@actor,true)"&&Equals(c.Commands[1].Value,actor.ToString("D")),"Transaction-local actor parameterized");
        await Reject(async()=>await DatabaseActorTransaction.RunAsync<int>(c,p,(_,_,_,_)=>throw new IOException("fixture rollback"),default),typeof(IOException));
        Check(c.Rollbacks==1&&c.State==ConnectionState.Closed,"Failure rolls back and closes lease");
        using var cancel=new CancellationTokenSource();
        await Reject(async()=>await DatabaseActorTransaction.RunAsync(c,p,(_,_,_,_)=>{cancel.Cancel();return Task.FromResult(1);},cancel.Token),typeof(OperationCanceledException));
        Check(c.Rollbacks==2&&c.Commits==1&&c.State==ConnectionState.Closed,"Cancellation cannot commit");
        c.Actor=null;
        await Reject(async()=>await DatabaseActorTransaction.RunAsync(c,p,(_,_,_,_)=>Task.FromResult(0),default),typeof(UnauthorizedAccessException));
        Check(c.Rollbacks==3&&c.State==ConnectionState.Closed,"Missing active mapping fails closed");
        c.Actor=Guid.NewGuid();var before=c.Commands.Count;var nextSubject=Guid.NewGuid();
        var nextActor=await DatabaseActorTransaction.RunAsync(c,Principal(nextSubject),(_,_,id,_)=>Task.FromResult(id),default);
        Check(nextActor==c.Actor&&Equals(c.Commands[before].Value,nextSubject),"Reuse resolves fresh subject, not prior actor");
        var other=new RecordingConnection(Guid.NewGuid());
        var entered=0;var gate=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<Guid> Overlap(DbConnection lease,DbTransaction tx,Guid id,CancellationToken ct)
        { if(Interlocked.Increment(ref entered)==2)gate.TrySetResult();await gate.Task.WaitAsync(TimeSpan.FromSeconds(2),ct);return id; }
        var values=await Task.WhenAll(DatabaseActorTransaction.RunAsync(c,p,Overlap,default),
            DatabaseActorTransaction.RunAsync(other,Principal(Guid.NewGuid()),Overlap,default));
        Check(values[0]!=values[1]&&other.Commits==1,"Independent concurrent leases retain separate contexts");
        await c.OpenAsync();
        await Reject(async()=>await DatabaseActorTransaction.RunAsync(c,p,(_,_,_,_)=>Task.FromResult(0),default),typeof(InvalidOperationException));
        await c.CloseAsync();
        return checks;
    }
}

internal sealed class RecordingConnection(Guid? actor):DbConnection
{
    ConnectionState state;public Guid? Actor=actor;public int Opens,Commits,Rollbacks;
    public RecordingTransaction? Current;
    public List<(string Text,object? Value,bool Bound)> Commands=[];
    [System.Diagnostics.CodeAnalysis.AllowNull] public override string ConnectionString {get;set;}="";
    public override string Database=>"synthetic";public override string DataSource=>"synthetic";
    public override string ServerVersion=>"none";public override ConnectionState State=>state;
    public override void ChangeDatabase(string databaseName)=>throw new NotSupportedException();
    public override void Open(){state=ConnectionState.Open;Opens++;}
    public override Task OpenAsync(CancellationToken ct){ct.ThrowIfCancellationRequested();Open();return Task.CompletedTask;}
    public override void Close(){state=ConnectionState.Closed;}
    protected override DbTransaction BeginDbTransaction(IsolationLevel level)=>Current=new(this,level);
    protected override DbCommand CreateDbCommand()=>new RecordingCommand(this);
}
internal sealed class RecordingTransaction(RecordingConnection connection,IsolationLevel level):DbTransaction
{
    public override IsolationLevel IsolationLevel=>level;protected override DbConnection DbConnection=>connection;
    public override void Commit()=>connection.Commits++;
    public override void Rollback()=>connection.Rollbacks++;
}
internal sealed class RecordingCommand(RecordingConnection connection):DbCommand
{
    readonly RecordingParameters parameters=new();
    [System.Diagnostics.CodeAnalysis.AllowNull] public override string CommandText{get;set;}="";
    public override int CommandTimeout{get;set;}=2;public override CommandType CommandType{get;set;}
    public override bool DesignTimeVisible{get;set;}public override UpdateRowSource UpdatedRowSource{get;set;}
    protected override DbConnection? DbConnection{get;set;}=connection;
    protected override DbParameterCollection DbParameterCollection=>parameters;
    protected override DbTransaction? DbTransaction{get;set;}
    public override void Cancel(){}public override void Prepare(){}
    protected override DbParameter CreateDbParameter()=>new RecordingParameter();
    public override int ExecuteNonQuery()=>throw new NotSupportedException();
    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)=>throw new NotSupportedException();
    public override object? ExecuteScalar(){connection.Commands.Add((CommandText,parameters.Count==1?parameters[0].Value:null,ReferenceEquals(DbTransaction,connection.Current)));
        return CommandText.StartsWith("SELECT id")?connection.Actor:"";}
}
internal sealed class RecordingParameter:DbParameter
{
    public override DbType DbType{get;set;}public override ParameterDirection Direction{get;set;}=ParameterDirection.Input;
    public override bool IsNullable{get;set;}
    [System.Diagnostics.CodeAnalysis.AllowNull] public override string ParameterName{get;set;}="";
    [System.Diagnostics.CodeAnalysis.AllowNull] public override string SourceColumn{get;set;}="";
    public override object? Value{get;set;}public override bool SourceColumnNullMapping{get;set;}
    public override int Size{get;set;}public override void ResetDbType(){}
}
internal sealed class RecordingParameters:DbParameterCollection
{
    readonly List<DbParameter> values=[];public override int Count=>values.Count;public override object SyncRoot=>this;
    public override int Add(object value){values.Add((DbParameter)value);return values.Count-1;}
    public override void AddRange(Array items){foreach(var value in items)Add(value!);}
    public override void Clear()=>values.Clear();public override bool Contains(object value)=>values.Contains((DbParameter)value);
    public override bool Contains(string name)=>IndexOf(name)>=0;public override void CopyTo(Array array,int index)=>((ICollection)values).CopyTo(array,index);
    public override IEnumerator GetEnumerator()=>values.GetEnumerator();public override int IndexOf(object value)=>values.IndexOf((DbParameter)value);
    public override int IndexOf(string name)=>values.FindIndex(p=>p.ParameterName==name);
    public override void Insert(int index,object value)=>values.Insert(index,(DbParameter)value);
    public override void Remove(object value)=>values.Remove((DbParameter)value);public override void RemoveAt(int index)=>values.RemoveAt(index);
    public override void RemoveAt(string name)=>values.RemoveAt(IndexOf(name));
    protected override DbParameter GetParameter(int index)=>values[index];protected override DbParameter GetParameter(string name)=>values[IndexOf(name)];
    protected override void SetParameter(int index,DbParameter value)=>values[index]=value;
    protected override void SetParameter(string name,DbParameter value)=>values[IndexOf(name)]=value;
}
