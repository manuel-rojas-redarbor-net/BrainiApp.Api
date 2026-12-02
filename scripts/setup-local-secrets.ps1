$project = "src/BrainiApp.Presentation/BrainiApp.Presentation.csproj"
$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$existingKey = dotnet user-secrets list --project $project | Where-Object { $_ -match '^Jwt:Key\s*=' }
if (-not $existingKey) {
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    $keyBytes = New-Object byte[] 48
    $rng.GetBytes($keyBytes)
    dotnet user-secrets set "Jwt:Key" ([Convert]::ToBase64String($keyBytes)) --project $project
    if ($LASTEXITCODE -ne 0) { throw "Could not save the JWT key." }
}
$legacyPassword = dotnet user-secrets list --project $project | Where-Object { $_ -match '^Admin:InitialPassword\s*=' }
if ($legacyPassword) {
    dotnet user-secrets remove "Admin:InitialPassword" --project $project | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Could not clear the legacy admin password secret." }
}
$securePassword = Read-Host "Enter a new password for admin (at least 12 characters)" -AsSecureString
$password = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePassword)
$configured = $false
try {
    $plainPassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($password)
    if ($plainPassword.Length -lt 12) { throw "The admin password must have at least 12 characters." }
    dotnet user-secrets set "Admin:ResetPassword" $plainPassword --project $project
    if ($LASTEXITCODE -ne 0) { throw "Could not save the admin password." }
    $configured = $true
    $env:ASPNETCORE_ENVIRONMENT = "Development"
    dotnet run --no-launch-profile --project $project -- --reset-admin-password
    if ($LASTEXITCODE -ne 0) { throw "Could not reset the admin password." }
    dotnet user-secrets remove "Admin:ResetPassword" --project $project
    if ($LASTEXITCODE -ne 0) { throw "Could not remove the temporary admin password secret." }
}
finally {
    if ($password -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($password) }
    if ($configured) { dotnet user-secrets remove "Admin:ResetPassword" --project $project | Out-Null }
    $plainPassword = $null
    $securePassword.Dispose()
    $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
}
