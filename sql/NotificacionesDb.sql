IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130000100_Initial'
)
BEGIN
    CREATE TABLE [EnviosCorreo] ([Id] bigint IDENTITY PRIMARY KEY,[Destinatario] nvarchar(254) NOT NULL,[Estado] nvarchar(20) NOT NULL,[FechaUtc] datetime2 NOT NULL);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130000100_Initial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130000100_Initial', N'8.0.22');
END;
GO

COMMIT;
GO
