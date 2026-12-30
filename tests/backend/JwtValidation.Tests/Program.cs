using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Conflumix.Api;
using Microsoft.IdentityModel.Tokens;

// Functional validation of the actual application policy using ephemeral local
// fixture keys. No hosted token, account, JWKS change or provider operation.
using var first=RSA.Create(2048);using var second=RSA.Create(2048);
var oldKey=new RsaSecurityKey(first){KeyId="fixture-old"};var newKey=new RsaSecurityKey(second){KeyId="fixture-new"};
const string issuer="https://fixture.invalid/auth/v1",audience="authenticated";
var handler=new JwtSecurityTokenHandler{MapInboundClaims=false};
var policy=SupabaseJwtPolicy.Create(issuer,audience);policy.IssuerSigningKey=oldKey;
var checks=0;
void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
string Token(SecurityKey? key=null,string? iss=null,string? aud=null,DateTime? expires=null,DateTime? notBefore=null)=>handler.WriteToken(new JwtSecurityToken(
    iss??issuer,aud??audience,[new Claim("sub",Guid.NewGuid().ToString("D")),new Claim("role","authenticated")],
    notBefore??DateTime.UtcNow.AddMinutes(-2),expires??DateTime.UtcNow.AddMinutes(5),
    new SigningCredentials(key??oldKey,SecurityAlgorithms.RsaSha256)));
void Reject(string token,string label,TokenValidationParameters? settings=null){
    try{handler.ValidateToken(token,settings??policy,out _);}catch(SecurityTokenException){checks++;return;}catch(ArgumentException){checks++;return;}
    throw new Exception("Accepted invalid fixture: "+label);
}
var principal=handler.ValidateToken(Token(),policy,out _);Check(Guid.TryParse(principal.FindFirst("sub")?.Value,out _),"Normal trusted signed subject accepted");
Reject(Token(iss:"https://wrong.invalid"),"issuer");Reject(Token(aud:"wrong-audience"),"audience");
Reject(Token(expires:DateTime.UtcNow.AddMinutes(-2),notBefore:DateTime.UtcNow.AddMinutes(-5)),"expired");
Reject(Token(notBefore:DateTime.UtcNow.AddMinutes(2)),"not-before");
Reject(Token(newKey),"unknown signing key");Reject("not-a-jwt","malformed");
var unsigned=handler.WriteToken(new JwtSecurityToken(issuer,audience,expires:DateTime.UtcNow.AddMinutes(5)));Reject(unsigned,"unsigned");
var parts=Token().Split('.');parts[2]=(parts[2][0]=='A'?"B":"A")+parts[2][1..];Reject(string.Join('.',parts),"signature");
var legacy=SupabaseJwtPolicy.Create(issuer,audience);var symmetric=new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(64));legacy.IssuerSigningKey=symmetric;legacy.ValidAlgorithms=[SecurityAlgorithms.HmacSha256];
var wrongAlgorithm=handler.WriteToken(new JwtSecurityToken(issuer,audience,expires:DateTime.UtcNow.AddMinutes(5),signingCredentials:new SigningCredentials(symmetric,SecurityAlgorithms.HmacSha384)));
Reject(wrongAlgorithm,"algorithm allowlist",legacy);
var rotation=SupabaseJwtPolicy.Create(issuer,audience);rotation.IssuerSigningKeys=[oldKey,newKey];
handler.ValidateToken(Token(newKey),rotation,out _);handler.ValidateToken(Token(oldKey),rotation,out _);checks+=2;
rotation.IssuerSigningKeys=[newKey];Reject(Token(oldKey),"retired key",rotation);
handler.ValidateToken(Token(expires:DateTime.UtcNow.AddSeconds(-20)),policy,out _);checks++;
Console.WriteLine($"PASS: {checks} actual JWT-policy signature/issuer/audience/expiry/not-before/algorithm/key-rotation/clock-skew fixture assertions; no provider traffic.");
