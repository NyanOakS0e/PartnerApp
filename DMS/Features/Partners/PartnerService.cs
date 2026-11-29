using System.Data;
using System.Data.Common;
using DMS.Context;
using DMS.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace DMS.Features.Partners;

public sealed class PartnerService(AppDbContext dbContext) : IPartnerService
{

    #region CreateAsync
    public async Task<Partner?> CreateAsync(CreatePartnerRequest request, CancellationToken cancellationToken)
    {
        var partnerType = request.PartnerType?.Trim();
        if (string.IsNullOrWhiteSpace(partnerType))
        {
            throw new ArgumentException("Partner type must contain a non-whitespace character.", nameof(request));
        }

        var initial = char.ToUpperInvariant(partnerType[0]);
        if (!char.IsLetter(initial))
        {
            throw new ArgumentException("Partner type must begin with a letter.", nameof(request));
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        await AcquireCreationLockAsync(transaction, cancellationToken);

        var duplicateExists = await dbContext.Partners.AnyAsync(
            partner => partner.PartnerMsisdn == request.PartnerMsisdn
                && partner.IsActive == true
                && partner.DeletedDate == null,
            cancellationToken);

        if (duplicateExists)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        var partnerCode = await GeneratePartnerCodeAsync(initial, cancellationToken);

        var partner = new Partner
        {
            Guid = Guid.NewGuid().ToString(),
            PartnerType = partnerType,
            PartnerCode = partnerCode,
            PartnerMsisdn = request.PartnerMsisdn,
            CreatedDate = DateTime.UtcNow,
            CreatedBy = "api",
            IsActive = true
        };

        dbContext.Partners.Add(partner);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);



        return partner;
    }

    #endregion


    #region GetByMsisdnAsync
    public Task<Partner?> GetByMsisdnAsync(int msisdn, CancellationToken cancellationToken) =>
        dbContext.Partners
            .AsNoTracking()
            .Where(partner => partner.PartnerMsisdn == msisdn
                && partner.IsActive == true
                && partner.DeletedDate == null)
            .OrderByDescending(partner => partner.CreatedDate)
            .ThenByDescending(partner => partner.Id)
            .FirstOrDefaultAsync(cancellationToken);

    #endregion


    #region GeneratePartnerCodeAsync

    private async Task<string> GeneratePartnerCodeAsync(char initial, CancellationToken cancellationToken)
    {
        var prefix = initial.ToString();
        var existingCodes = await dbContext.Partners
            .AsNoTracking()
            .Where(partner => partner.PartnerCode != null && partner.PartnerCode.StartsWith(prefix))
            .Select(partner => partner.PartnerCode!)
            .ToListAsync(cancellationToken);

        var lastSequence = existingCodes
            .Select(ParseSequence)
            .DefaultIfEmpty(0)
            .Max();

        if (lastSequence == int.MaxValue)
        {
            throw new InvalidOperationException($"No partner codes remain for type initial '{initial}'.");
        }

        return $"{initial}{lastSequence + 1:D6}";
    }

    #endregion

    #region ParseSequence
    private static int ParseSequence(string partnerCode)
    {
        var sequencePart = partnerCode.Length > 1 && int.TryParse(partnerCode.AsSpan(1), out var sequence) 
                            ? sequence : 0;
        return sequencePart;
    }


    #endregion

    #region AcquireCreationLockAsync
    private async Task AcquireCreationLockAsync(
        IDbContextTransaction transaction,
        CancellationToken cancellationToken)
    {
        var connection = dbContext.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = "sys.sp_getapplock";
        command.CommandType = CommandType.StoredProcedure;

        AddParameter(command, "@Resource", "DMS:Partner:Create");
        AddParameter(command, "@LockMode", "Exclusive");
        AddParameter(command, "@LockOwner", "Transaction");
        AddParameter(command, "@LockTimeout", 10000);

        var returnValue = command.CreateParameter();
        returnValue.Direction = ParameterDirection.ReturnValue;
        command.Parameters.Add(returnValue);

        await command.ExecuteNonQueryAsync(cancellationToken);
        if (Convert.ToInt32(returnValue.Value) < 0)
        {
            throw new TimeoutException("Could not acquire the partner creation lock.");
        }
    }

    #endregion


    private static void AddParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
