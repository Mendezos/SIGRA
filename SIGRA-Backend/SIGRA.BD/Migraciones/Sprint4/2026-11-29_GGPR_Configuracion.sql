IF NOT EXISTS(SELECT 1 FROM dbo.ConfiguracionGiras WHERE Id=1)
    INSERT dbo.ConfiguracionGiras(Id,MinutosJornada) VALUES(1,480);
