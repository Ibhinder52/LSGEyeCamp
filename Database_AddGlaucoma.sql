-- Run once on the LSGUnified database before deploying the Glaucoma (IOP) feature.
USE [LSGUnified];
GO

IF COL_LENGTH('dbo.EyeCamp', 'LeftEyeIop') IS NULL
    ALTER TABLE [dbo].[EyeCamp] ADD [LeftEyeIop] DECIMAL(5,1) NULL;
IF COL_LENGTH('dbo.EyeCamp', 'RightEyeIop') IS NULL
    ALTER TABLE [dbo].[EyeCamp] ADD [RightEyeIop] DECIMAL(5,1) NULL;
IF COL_LENGTH('dbo.EyeCamp', 'LeftEyeGlaucomaStatus') IS NULL
    ALTER TABLE [dbo].[EyeCamp] ADD [LeftEyeGlaucomaStatus] NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.EyeCamp', 'RightEyeGlaucomaStatus') IS NULL
    ALTER TABLE [dbo].[EyeCamp] ADD [RightEyeGlaucomaStatus] NVARCHAR(50) NULL;
GO
