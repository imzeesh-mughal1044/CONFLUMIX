using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Conflumix.Api;

public sealed record HavenProfileInput(
    string Name = "", string OrganizationType = "", string Mission = "", string Description = "",
    int? EstablishmentYear = null, string RegistrationNumber = "", string Email = "", string Phone = "",
    string Whatsapp = "", string Address = "", string City = "", string OperationalArea = "",
    string Representative = "", string Designation = "", string Website = "",
    string[]? SocialLinks = null, string[]? BeneficiaryGroups = null, string PreviousActivities = "",Guid? LocationId=null,bool ClearLocation=false);
public sealed record HavenProfileWrite(HavenProfileInput Profile, int Version = 0, bool Complete = false);

/// <summary>Information availability only; never authenticity, legal status or charity competence.</summary>
public static class HavenProfileRules
{
    public static readonly string[] Required = ["name", "organizationType", "mission", "description", "email", "phone", "address", "city", "operationalArea", "representative", "designation", "beneficiaryGroups"];
    public static readonly string[] Types = ["ngo", "non_profit", "community_center", "welfare_shelter", "other"];
    public static HavenProfileInput Clean(HavenProfileInput p) => p with {
        Name=p.Name?.Trim()??"", OrganizationType=p.OrganizationType?.Trim()??"", Mission=p.Mission?.Trim()??"",
        Description=p.Description?.Trim()??"", RegistrationNumber=p.RegistrationNumber?.Trim()??"",
        Email=p.Email?.Trim()??"", Phone=p.Phone?.Trim()??"", Whatsapp=p.Whatsapp?.Trim()??"",
        Address=p.Address?.Trim()??"", City=p.City?.Trim()??"", OperationalArea=p.OperationalArea?.Trim()??"",
        Representative=p.Representative?.Trim()??"", Designation=p.Designation?.Trim()??"", Website=p.Website?.Trim()??"",
        PreviousActivities=p.PreviousActivities?.Trim()??"",
        SocialLinks=(p.SocialLinks??[]).Select(x=>x?.Trim()??"").Where(x=>x.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
        BeneficiaryGroups=(p.BeneficiaryGroups??[]).Select(x=>x?.Trim()??"").Where(x=>x.Length>0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
    };
    public static string[] Missing(HavenProfileInput p)
    {
        var json=JsonSerializer.SerializeToElement(p,JsonSerializerOptions.Web);
        return Required.Where(key => !json.TryGetProperty(key,out var v) || (v.ValueKind==JsonValueKind.Array ? v.GetArrayLength()==0 : string.IsNullOrWhiteSpace(v.GetString()))).ToArray();
    }
    public static Dictionary<string,string[]> Validate(HavenProfileInput p, bool complete, int year)
    {
        var errors=new Dictionary<string,string[]>();
        void Error(string key,string message)=>errors[key]=[message];
        if(p.Name.Length is <2 or >160) Error("name","Enter an organization name (2–160 characters).");
        if(p.OrganizationType!=""&&!Types.Contains(p.OrganizationType))Error("organizationType","Choose a supported organization type.");
        var json=JsonSerializer.SerializeToElement(p,JsonSerializerOptions.Web);
        foreach(var field in json.EnumerateObject())
            if(field.Value.ValueKind==JsonValueKind.String && field.Value.GetString()!.Length > (field.Name is "description" or "previousActivities" ? 4000 : field.Name=="mission" ? 1000 : field.Name=="website" ? 1000 : 500))
                Error(field.Name,"This value exceeds its supported length.");
        if(p.EstablishmentYear is int y && (y<1800||y>year))Error("establishmentYear","Choose an establishment year from 1800 to the current year.");
        if(p.Email!=""&&(!MailAddress.TryCreate(p.Email,out var email)||email.Address!=p.Email))Error("email","Enter a valid official email.");
        foreach(var (key,value) in new[]{("phone",p.Phone),("whatsapp",p.Whatsapp)})
            if(value!=""&&(!Regex.IsMatch(value,@"^\+?[0-9 ()-]{7,30}$")||value.Count(char.IsAsciiDigit) is <7 or >15))Error(key,"Enter a valid contact number (7–15 digits).");
        static bool Link(string s)=>s.Length<=1000&&Uri.TryCreate(s,UriKind.Absolute,out var u)&&u.Scheme is "https" or "http"&&string.IsNullOrEmpty(u.UserInfo);
        if(p.Website!=""&&!Link(p.Website))Error("website","Enter an HTTP(S) website without embedded credentials.");
        if((p.SocialLinks?.Length??0)>10||(p.SocialLinks??[]).Any(x=>!Link(x)))Error("socialLinks","Use up to ten valid HTTP(S) social links.");
        if((p.BeneficiaryGroups?.Length??0)>20||(p.BeneficiaryGroups??[]).Any(x=>x.Length>100))Error("beneficiaryGroups","Use up to twenty beneficiary groups of at most 100 characters.");
        if(complete)foreach(var key in Missing(p))Error(key,"Complete this field before opening Organization Studio.");
        return errors;
    }
}
