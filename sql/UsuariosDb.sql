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
    CREATE TABLE [Perfiles] ([UsuarioId] nvarchar(450) NOT NULL PRIMARY KEY,[Nombre] nvarchar(120) NOT NULL,[Email] nvarchar(254) NOT NULL,[Telefono] nvarchar(30) NULL,[Ciudad] nvarchar(160) NULL,[ActualizadoUtc] datetime2 NOT NULL);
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
