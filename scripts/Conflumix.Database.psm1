function New-ConflumixDatabaseConnection {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)][string]$ConnectionString,
        [ValidateRange(1, 10)][int]$MaximumPoolSize = 4,
        [switch]$TransactionPoolDiagnostic
    )

    $builder = [System.Data.Common.DbConnectionStringBuilder]::new()
    # This type implements IDictionary. PowerShell's property adapter turns
    # `$builder.ConnectionString = ...` into a dictionary entry instead.
    $builder.set_ConnectionString($ConnectionString)
    if ($TransactionPoolDiagnostic) { $builder['Port'] = 6543 }
    $builder['Pooling'] = $true
    $builder['Maximum Pool Size'] = $MaximumPoolSize
    $builder['Minimum Pool Size'] = 0
    $builder['Connection Idle Lifetime'] = 30
    $builder['Connection Pruning Interval'] = 5
    $builder['Max Auto Prepare'] = 0
    $builder['No Reset On Close'] = $false
    $builder['Application Name'] = 'CONFLUMIX.Api.Local'
    $port = if ($builder.ContainsKey('Port')) { [int]$builder['Port'] } else { 5432 }
    [pscustomobject]@{
        ConnectionString = $builder.get_ConnectionString()
        Settings = [pscustomobject]@{
            Port = $port
            Pooling = $true
            MaximumPoolSize = $MaximumPoolSize
            MinimumPoolSize = 0
            IdleLifetimeSeconds = 30
            PruningIntervalSeconds = 5
            MaxAutoPrepare = 0
            ResetOnClose = $true
            Scope = 'Child process only; original endpoint, credentials and TLS retained'
        }
    }
}

Export-ModuleMember -Function New-ConflumixDatabaseConnection
