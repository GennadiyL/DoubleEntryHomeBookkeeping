-- Optional sample data. Apply once, after 001 and 002.
-- Cash balance 874.50 UAH; groceries 125.50 UAH; Rebalancing -1000.00 UAH.
-- All GUID IDs use Guid.ToByteArray BLOB format. Cache values already rebuilt.
INSERT INTO "Currency" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "Code", "Symbol", "EnglishName", "Name",
                        "IsFavorite", "Order")
VALUES (X'00000000000000000000000000000007', NULL, NULL, 0, 'USD', '$', 'US Dollar', 'USD', 0, 1);
INSERT INTO "AccountGroup" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "Name", "Description", "Order",
                            "IsFavorite", "ParentId")
VALUES (X'00000000000000000000000000000101', NULL, NULL, 0, 'Daily', NULL, 0, 0, X'CCBBD022EC37F44AB5C79CAF34FEC1E9');
INSERT INTO "CategoryGroup" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "Name", "Description", "Order",
                             "IsFavorite", "ParentId")
VALUES (X'00000000000000000000000000000102', NULL, NULL, 0, 'Daily', NULL, 0, 0, X'F633B0CD86862242B33F66B5A3BF2948');
INSERT INTO "CorrespondentGroup" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "Name", "Description", "Order",
                                  "IsFavorite", "ParentId")
VALUES (X'00000000000000000000000000000103', NULL, NULL, 0, 'Daily', NULL, 0, 0, X'FEA1199C579C0347910579075987EE45');
INSERT INTO "ProjectGroup" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "Name", "Description", "Order",
                            "IsFavorite", "ParentId")
VALUES (X'00000000000000000000000000000104', NULL, NULL, 0, 'Daily', NULL, 0, 0, X'F685937CF22847498B44E81DD8D01949');
INSERT INTO "TemplateGroup" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "Name", "Description", "Order",
                             "IsFavorite", "ParentId")
VALUES (X'00000000000000000000000000000105', NULL, NULL, 0, 'Daily', NULL, 0, 0, X'4FA832B2D8476E42AA54BA8771B8B6DE');
INSERT INTO "Category" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "Name", "Description", "Order", "IsFavorite",
                        "GroupId")
VALUES (X'00000000000000000000000000000020', NULL, NULL, 0, 'Groceries', NULL, 0, 0, X'F633B0CD86862242B33F66B5A3BF2948');
INSERT INTO "Correspondent" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "Name", "Description", "Order",
                             "IsFavorite", "GroupId")
VALUES (X'00000000000000000000000000000021', NULL, NULL, 0, 'Shop', NULL, 0, 0, X'FEA1199C579C0347910579075987EE45');
INSERT INTO "Project" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "Name", "Description", "Order", "IsFavorite",
                       "GroupId")
VALUES (X'00000000000000000000000000000022', NULL, NULL, 0, 'Household', NULL, 0, 0, X'F685937CF22847498B44E81DD8D01949');
INSERT INTO "Account" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "Name", "Description", "Order", "IsFavorite",
                       "GroupId", "CurrencyId", "CategoryId", "CorrespondentId", "ProjectId")
VALUES (X'00000000000000000000000000000011', NULL, NULL, 0, 'Cash UAH', NULL, 1, 1, X'CCBBD022EC37F44AB5C79CAF34FEC1E9',
        X'577D66E54E1F26408A43D720A3CF9ED0', NULL, NULL, NULL);
INSERT INTO "Account" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "Name", "Description", "Order", "IsFavorite",
                       "GroupId", "CurrencyId", "CategoryId", "CorrespondentId", "ProjectId")
VALUES (X'00000000000000000000000000000012', NULL, NULL, 0, 'Groceries UAH', NULL, 2, 0, X'CCBBD022EC37F44AB5C79CAF34FEC1E9',
        X'577D66E54E1F26408A43D720A3CF9ED0', X'00000000000000000000000000000020', X'00000000000000000000000000000021',
        X'00000000000000000000000000000022');
INSERT INTO "CurrencyRate" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "CurrencyId", "Date", "Rate",
                            "Description")
VALUES (X'00000000000000000000000000000008', NULL, NULL, 0, X'00000000000000000000000000000007', '1970-01-01', 412500, NULL);
INSERT INTO "Template" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "Name", "Description", "Order", "IsFavorite",
                        "GroupId")
VALUES (X'00000000000000000000000000000030', NULL, NULL, 0, 'Groceries', 'Weekly groceries', 0, 0,
        X'4FA832B2D8476E42AA54BA8771B8B6DE');
INSERT INTO "TemplateEntry" ("Id", "TemplateId", "AccountId", "Position", "Amount")
VALUES (X'00000000000000000000000000000031', X'00000000000000000000000000000030', X'00000000000000000000000000000011', 0,
        -1000000);
INSERT INTO "TemplateEntry" ("Id", "TemplateId", "AccountId", "Position", "Amount")
VALUES (X'00000000000000000000000000000032', X'00000000000000000000000000000030', X'00000000000000000000000000000012', 1,
        1000000);
INSERT INTO "Transaction" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "DateTime", "State", "Description")
VALUES (X'00000000000000000000000000000040', NULL, NULL, 0, '2026-10-01 12:00:00', 3, 'Opening cash');
INSERT INTO "Transaction" ("Id", "EditRevision", "DeleteRevision", "ModificationType", "DateTime", "State", "Description")
VALUES (X'00000000000000000000000000000050', NULL, NULL, 0, '2026-10-02 12:00:00', 3, 'Groceries');
INSERT INTO "TransactionEntry" ("Id", "TransactionId", "AccountId", "Position", "CumulativeAmount", "Amount", "Rate")
VALUES (X'00000000000000000000000000000041', X'00000000000000000000000000000040', X'00000000000000000000000000000011', 0,
        10000000, 10000000, 10000);
INSERT INTO "TransactionEntry" ("Id", "TransactionId", "AccountId", "Position", "CumulativeAmount", "Amount", "Rate")
VALUES (X'00000000000000000000000000000042', X'00000000000000000000000000000040', X'DC54E0E3F897F44DBCC04CBCCC32726B', 1,
        -10000000, -10000000, 10000);
INSERT INTO "TransactionEntry" ("Id", "TransactionId", "AccountId", "Position", "CumulativeAmount", "Amount", "Rate")
VALUES (X'00000000000000000000000000000051', X'00000000000000000000000000000050', X'00000000000000000000000000000012', 0, 1255000,
        1255000, 10000);
INSERT INTO "TransactionEntry" ("Id", "TransactionId", "AccountId", "Position", "CumulativeAmount", "Amount", "Rate")
VALUES (X'00000000000000000000000000000052', X'00000000000000000000000000000050', X'00000000000000000000000000000011', 1, 8745000,
        -1255000, 10000);
