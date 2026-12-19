# Run from a local Git checkout with the selected tag available. Separate builds and fresh
# processes. The framework and fixture are shared. No game or save is opened.
# Optionally supply the two local story-ids.tsv files produced by Build.ps1.
# From v1.2.7, also check order-choices.tsv. From v1.2.8, check harvest-evidence.tsv.
param([ValidateRange(1,31)][int]$Rounds = 9,
    [ValidateSet('v1.1.1','v1.2.0','v1.2.1','v1.2.2','v1.2.3','v1.2.4','v1.2.5','v1.2.6','v1.2.7','v1.2.8','v1.2.9','v1.2.10','v1.2.11','v1.2.12','v1.2.13','v1.2.14','v1.2.15','v1.2.16','v1.2.17','v1.2.18','v1.2.19','v1.2.20','v1.2.21','v1.2.22','v1.2.23','v1.2.24',
        'v1.2.25','v1.2.26','v1.2.27','v1.2.28','v1.2.29','v1.2.30','v1.2.31','v1.2.32','v1.2.33','v1.2.34','v1.2.35','v1.2.36',
        'v1.2.37','v1.2.38','v1.2.39','v1.2.40','v1.2.41','v1.2.42','v1.2.43','v1.2.44','v1.2.45','v1.2.46','v1.2.47','v1.2.48','v1.2.49',
        'v1.2.50','v1.2.51','v1.2.52','v1.2.53','v1.2.54','v1.2.55','v1.2.56','v1.2.57','v1.2.58','v1.2.59','v1.2.60','v1.2.61',
        'v1.2.62','v1.2.63','v1.2.64','v1.2.65','v1.2.66','v1.2.67','v1.2.68','v1.2.69','v1.3.0','v1.3.1','v1.3.2','v1.3.3','v1.3.4','v1.3.5','v1.3.6','v1.3.7','v1.3.8','v1.3.9','v1.3.10','v1.3.11','v1.3.12','v1.3.13','v1.3.14','v1.3.15','v1.3.16','v1.3.17','v1.3.18','v1.3.19','v1.3.20','v1.3.21','v1.3.22','v1.3.23','v1.3.24','v1.3.25','v1.3.26','v1.3.27','v1.3.28','v1.3.29','v1.3.30')][string]$Baseline = 'v1.3.30',
    [ValidateNotNullOrEmpty()][string]$PriorJournal,
    [ValidateNotNullOrEmpty()][string]$CurrentJournal)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($PSBoundParameters.ContainsKey('PriorJournal') -ne $PSBoundParameters.ContainsKey('CurrentJournal')) {
    throw 'Supply both -PriorJournal and -CurrentJournal or omit both.'
}
$journalHashes = @{
    'v1.2.61' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.60' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.59' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.58' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.57' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.56' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.55' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.54' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.53' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.52' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.51' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.50' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.49' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.48' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.47' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.46' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.45' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.44' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.43' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.42' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.41' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.40' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.39' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.38' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.37' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.36' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.35' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.34' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.33' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.32' = 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB'
    'v1.2.31' = '8F2385CA5E005A9F49B4E94017E2E617E04B3ABB69EE668DC1D39FBEF09D5A4E'
    'v1.2.30' = '8F2385CA5E005A9F49B4E94017E2E617E04B3ABB69EE668DC1D39FBEF09D5A4E'
    'v1.2.29' = '8C3A6D150C30119E8468393FECD509736C375DCED2D02364C9323BB0C6E29A69'
    'v1.2.28' = 'EE5B78FE9277D582AF435CA3A742FDB0529C4D67C7254B8C69B0765A98571B18'
    'v1.2.27' = '2C86D776C1E71D658AFC697C12DADA2452D9133E8842D85D0ECDCF1346B07D51'
    'v1.2.26' = '050A9DC06A2A9E1008FF047D7000F096F5CA04F244831BEC7AF165C87AC4D823'
    'v1.2.5' = 'F14A8B729D7006E6ABF0703A93C7C21936FC6BBCB332BE6D17F353C660A50C7D'
    'v1.2.6' = '39C80CD4F1161F0B27FD5D3BCCBDE669A21233C22BA1C84F6AAAFB21DB1A671D'
    'v1.2.7' = 'CEFB26C9283AD2B27D8B51B6DC2AF7C54F1B8A81A0163D39A357CC0BB3C5DD56'
    'v1.2.8' = 'F8089F5226E05D30AA8804A45AD8811EB6B1365E70DE47B8FF188295428D5FE7'
    'v1.2.9' = '5ADBB6BC1B63E8482F3231D582F88AE417F12C135061FBA7F880344582A0A9D8'
    'v1.2.10' = 'D951988FF1ADDDEAEFC87ABB9DF0AC380BDC42B932DA4546CBBA64C281A042AC'
    'v1.2.11' = '9AAD23718E00D2C2948F695CC3F1F73D8AB35697436CEB3184F1C1627075BB8B'
    'v1.2.12' = 'F5D4789C080B9DEEE508DC2613DA9BD2C9773A641470B2B85EF5ACF85E257EEE'
    'v1.2.13' = 'B6398D9123051BD60FA3AB2F9FF0DD9E73A89FB568FDE623032F31127D47A393'
    'v1.2.14' = '6CB7FB85888B24E2A317ABEAE9F5C4F05FE85AC6DC2E4A0B43A88C0B2838AEA8'
    'v1.2.15' = '78F1BF2279C89282BC3643DA066BAFC55B6D36883A20834AB1996090236AFCA3'
    'v1.2.16' = 'A23B215D43D246BD396C93C4097695C8749A459937492DC83B5F3773CBF17685'
    'v1.2.17' = 'A23B215D43D246BD396C93C4097695C8749A459937492DC83B5F3773CBF17685'
    'v1.2.18' = '1A5192A7B5891D88C2C9FD0A6DD5FFFD3DE6C5D5D5047D1B4C241F7C60405051'
    'v1.2.19' = '08BBED1F83155CDB4FED6E2F0D62B5B61822598E811E791269559F3E57538709'
    'v1.2.20' = '2CD3907B92ABB57C46782D27CAFB5E488341B5EC558DA62BE0D1195B331C5751'
    'v1.2.21' = '72FE6635AA473366333B6B7897D555C99B7D9CA585B0DA46A3E924A1049AA38D'
    'v1.2.22' = '44D9A9A34276CFA4DC0C3F66920C2F1431460A06514CD1386356E83D3BD97307'
    'v1.2.23' = '3AF600D5BA398EB69AA037F2F0689AB0BE4A222F824CF52F3F2701961BE30A54'
    'v1.2.24' = 'DCD73EF87D829294A1D265565A8EF62F94F3BFF9B7F090AAC0C11D9167794A59'
    'v1.2.25' = '49B3F814E94CDD0F9105836D424C06271E9FEA9C5399969E26A0AB76F755423C'
}
$reportHashes = @{
    'v1.2.61' = '328C926BF07948EE64A120755DA956D2FDFD88F83148BE7D6325555278319E17'
    'v1.2.60' = '328C926BF07948EE64A120755DA956D2FDFD88F83148BE7D6325555278319E17'
    'v1.2.59' = '328C926BF07948EE64A120755DA956D2FDFD88F83148BE7D6325555278319E17'
    'v1.2.58' = '328C926BF07948EE64A120755DA956D2FDFD88F83148BE7D6325555278319E17'
    'v1.2.57' = '328C926BF07948EE64A120755DA956D2FDFD88F83148BE7D6325555278319E17'
    'v1.2.56' = '328C926BF07948EE64A120755DA956D2FDFD88F83148BE7D6325555278319E17'
    'v1.2.55' = '328C926BF07948EE64A120755DA956D2FDFD88F83148BE7D6325555278319E17'
    'v1.2.54' = '328C926BF07948EE64A120755DA956D2FDFD88F83148BE7D6325555278319E17'
    'v1.2.53' = '328C926BF07948EE64A120755DA956D2FDFD88F83148BE7D6325555278319E17'
    'v1.2.52' = '328C926BF07948EE64A120755DA956D2FDFD88F83148BE7D6325555278319E17'
    'v1.2.51' = '328C926BF07948EE64A120755DA956D2FDFD88F83148BE7D6325555278319E17'
    'v1.2.50' = '328C926BF07948EE64A120755DA956D2FDFD88F83148BE7D6325555278319E17'
    'v1.2.49' = '328C926BF07948EE64A120755DA956D2FDFD88F83148BE7D6325555278319E17'
    'v1.2.48' = 'E297E6DCAE26E455859808BB2DCD755CF9D42473B25D362D901CDA09DFE20676'
    'v1.2.47' = '209AE9D011BCCA15A1E3F5733D5098A19D0300C5734B8251730E2EC1E0B24593'
    'v1.2.46' = '114457BF39F4FF52C35A2DC701D2EC5CB95F20D52ACA464D36F1D18ED319B8C9'
    'v1.2.45' = '0BE6368FCC6E531E1020C5C67064B5E0D57D8946AEAD44FEA35C057B89DA995A'
    'v1.2.44' = '0BE6368FCC6E531E1020C5C67064B5E0D57D8946AEAD44FEA35C057B89DA995A'
    'v1.2.43' = '0BE6368FCC6E531E1020C5C67064B5E0D57D8946AEAD44FEA35C057B89DA995A'
    'v1.2.42' = '0BE6368FCC6E531E1020C5C67064B5E0D57D8946AEAD44FEA35C057B89DA995A'
    'v1.2.41' = '0BE6368FCC6E531E1020C5C67064B5E0D57D8946AEAD44FEA35C057B89DA995A'
    'v1.2.40' = '0BE6368FCC6E531E1020C5C67064B5E0D57D8946AEAD44FEA35C057B89DA995A'
    'v1.2.39' = '0BE6368FCC6E531E1020C5C67064B5E0D57D8946AEAD44FEA35C057B89DA995A'
    'v1.2.38' = '0BE6368FCC6E531E1020C5C67064B5E0D57D8946AEAD44FEA35C057B89DA995A'
    'v1.2.37' = '08D276AB7C590D8921CF7700EE18FC6690982390F26A8EB1A6D61DE158CFAF7B'
    'v1.2.36' = 'D150DC63977FF9F99B616F0370AD3B243FB48E98244D0F310834EA96C491E2BD'
    'v1.2.35' = '9700C8CE2B2643BD78B1BE14455E28FD588146C34D8CD11073B0EC47F99DB16C'
    'v1.2.34' = 'DB70809A6025EF95686D61D38EED944D45CED6F4B0411D7F89DE2631E188B4FA'
    'v1.2.33' = '7B29039600B10B48C4AD8379EF63F04A5112842861C51FBD1135AAB04FA2470A'
    'v1.2.32' = '7B29039600B10B48C4AD8379EF63F04A5112842861C51FBD1135AAB04FA2470A'
    'v1.2.31' = '9274AD8CFE6EECBA89DF35F2E9A3B22BB7C1A2A9273E30C5D96334314D94C9DE'
    'v1.2.30' = '9274AD8CFE6EECBA89DF35F2E9A3B22BB7C1A2A9273E30C5D96334314D94C9DE'
    'v1.2.29' = '36DD710C866883869066E0BD1C8B014140D2494CC8CE99AFBC2E55D67E7FEAEC'
    'v1.2.28' = '45DA4B21BFDE38D36AE4C6BCB15D0C52DE7963D428466EAB7F11A58B3179A384'
    'v1.2.27' = 'CD9FC750A027330498603966329A529AD9FA3947673AD8109E67DC47D368AA4E'
    'v1.2.26' = 'CBC201798731B103ED10CE3501DF08916911EBEAC1BE8CCAE3F3A1F96A2DF573'
    'v1.2.8' = '4D9B3B4E008AB7154D271B27CB02F1335CB2675A28F28C66288781D3709312AF'
    'v1.2.9' = 'F465D0506E576D08A81C1FE193603BBA6857231E08DF468C71AAF3FCD7490A9F'
    'v1.2.10' = '62799B7242F26190F5DA1A5FC3078EAF2582BF335AB1439ACD0D1F6AA6553F69'
    'v1.2.11' = '0A46F954F745CB0B58DE587E0148C644A7BBD068E730C089AEB67DBC65E63C01'
    'v1.2.12' = '9CF7FB5092D2DF26D693B415333B61FBADCCED351B4342C8D58F5F757333E74A'
    'v1.2.13' = '32CF17AD7AD6B3EA7506EBC7289BA20C9533E018B0889FA5FC10321045F353D4'
    'v1.2.14' = '63B9A2F3E0D15B502A664948F073D0A6079C49991882AF801EC56279D6162CE3'
    'v1.2.15' = 'D99FC8A18998B27DA95C88884F2911E1467465F89191AF25244659E53FD2DBD0'
    'v1.2.16' = '0E521034A27D3E180B600AA357F5D0F9BC534328B54AA49118E6716BA478B903'
    'v1.2.17' = 'C955CE74618E0F66D34B6BC115AB9091FE841CAF9141BBC7D6CDBC2640767E32'
    'v1.2.18' = 'DA505B914274A056D8030841E0790D1AB9C6FE97B71B7F887CFC1A0EC668D87A'
    'v1.2.19' = '26D58BF67B55055E8CDA55E1BE226E9C1B8CA6FC0DAE84EE2CCF1DC27354D15B'
    'v1.2.20' = 'DFD23C4B089D4527D513B6786A984DFC0BAEBE8485A7CD4C2A1CFC840D391761'
    'v1.2.21' = 'B82E5A6C77D5392CBF4CFEA3E67464A50D696BB6C71264EEB2644596300CF846'
    'v1.2.22' = '14B5111CEF21A8BE9BD723FBDA727F40C3029FD781B7F642006F06C7AD9BDCAE'
    'v1.2.23' = '571B31A0AC7B0A354AAEFEF5C80D11A7712BD292CDEC098F6F864A93FE968C6E'
    'v1.2.24' = 'C73B3A686D2C28CAA94A26326C3E51ED6CE046FFEE95489FC0FDB64DA46BC0FF'
    'v1.2.25' = '8C7DB984C9F6246D67CC457EFB5721B19A822F4286C8C822013A80C6E8A55611'
}
# The 1.3.10 review changes 21 optional flags and one earlier-scene
# reference. All journal phases, grouping and counter fields stay pinned.
$storyReviewHash = '3AB2EFC1CE72F2B4CEB865698BA2B259B85A8E7C7A919C48A07E5A97608B1352'
$claireReviewHash = 'F0F77A2EBB8F529C5E5209610AC094EEC689A62B25BD9B55459EFDF5384060A8'
$sameJournal = @{
    'v1.3.30' = '4bf0875e4ab0db6de43fdfbdc699584bd9e42ccc'
    'v1.3.29' = '7ff0b7a9f81f5330cff76c68ef472236a4b967dd'
    'v1.3.28' = 'eeff675e0e2e9d8eb04a9caa8dbb3b3c8e21cc6e'
    'v1.3.27' = '14085b7ed36bf45fbf398f1fd39719a9a2d913fd'
    'v1.3.26' = '557badce71d98e8f686ab9972d734ed5b9280b8d'
    'v1.3.25' = 'a69225b79b9f72b5baee002197bcc83609fe9894'
    'v1.3.24' = '40622fc1860f5178199383a8128d3d142b9eed1b'
    'v1.3.23' = 'e5e5f0011b5aabe3773856fb30667f881f292cfb'
    'v1.3.22' = '41cd31da8a4a1ae51804c4aa5cb7705c9ffcb397'
    'v1.3.21' = '0f14740b94115fa76445bcc6b4940d38a35e85c8'
    'v1.3.20' = '0bad57177efeb4a5815862e3380b216641b4dd47'
    'v1.3.19' = 'c448485e3cff23fdbf96512f5907641f8e8f4cca'
    'v1.3.18' = 'aaa2d7e571a4b0a926d9425a7b924355525cb086'
    'v1.3.17' = '48ac5b03b9abfec5de8fc9eb6b92512ec6f98a7e'
    'v1.3.16' = '8afd9f6ba5dce880c69648c344d15c47f328a1c9'
    'v1.3.15' = 'c42309638211a624a88bfe9b8ad770e164bb93d0'
    'v1.3.14' = '63c414faca3d719358373e57af9589fb557a9d85'
    'v1.3.13' = 'c6dd62368262062977d52420c6465ce3c7de13c6'
    'v1.3.12' = '4c776d8d6da5b7c6da385e8f162bc3c13bb6bd66'
    'v1.3.11' = 'e70cdbd31a25ec0d7e03c1c3c738bf9a6bb514c8'
    'v1.3.10' = 'f8553f19df433c1a00a756f1cf18797d24dbe2f7'
    'v1.3.9' = 'c0a45a6917e8cb7904b6f0ee8de39047fd627d9e'
    'v1.3.8' = '4a0189a5e1a24520077e9ec887b1e8ddbfeea925'
    'v1.3.7' = '2a99104f689fca1fbaf314676e1e5150c6895a4a'
    'v1.3.6' = '148ae7f10a037fb80ea79482de08e82d8c0a9b4c'
    'v1.3.5' = 'e7626ea0f0408793537ec447cc7002fad17522f7'
    'v1.3.4' = '09411fe659de5e33b52dd7cd96336cf59afd1afc'
    'v1.3.3' = 'aa33153b9065c61cfe340496a1a45a30e5031c9a'
    'v1.3.2' = '1a806bd5624a97fa6e0db18d91b8047697bc3100'
    'v1.3.1' = 'dafb3b95c8f5df4030f09fb2478e9ecb85091ad7'
    'v1.3.0' = '941e0f25916f54f4b6a9a38a1a7f0441058184bb'
    'v1.2.69' = '22a095f3b08de54719756d795bb9f07996ae5d15'
    'v1.2.68' = '78a9fb49cfdb2767f45138a6ed98d4db40329e66'
    'v1.2.67' = 'b95fb14f1f595381ed3a84bf717ca615fc51fec6'
    'v1.2.66' = '24725de8d8287f8d5680e0223af9d9bf5beda434'
    'v1.2.65' = '03d924953f10d30937cfba055f7172f0a500483e'
    'v1.2.64' = 'dbf0c705b813cba5a1a9fb7ac45236531f3d941d'
    'v1.2.63' = '6fa4f1b7c649adde10bc613d166867a9383b03ce'
    'v1.2.62' = '9f3d007992f3307dab42256b8c8d6457d9076769'
}
foreach ($tag in $sameJournal.Keys) {
    $journalHashes[$tag] = $journalHashes['v1.2.61']
    $reportHashes[$tag] = if ([version]$tag.Substring(1) -ge [version]'1.3.25') { $claireReviewHash }
        elseif ([version]$tag.Substring(1) -ge [version]'1.3.10') { $storyReviewHash }
        else { $reportHashes['v1.2.61'] }
}
if ($PriorJournal -and !$journalHashes.ContainsKey($Baseline)) {
    throw "No journal phase fingerprint for $Baseline. Omit both journal paths for this baseline."
}

$release = [version]($Baseline.Substring(1))
$expectedPairs = if ($release -ge [version]'1.2.49') { 845 }
    elseif ($release -ge [version]'1.2.48') { 844 }
    elseif ($release -ge [version]'1.2.47') { 841 }
    elseif ($release -ge [version]'1.2.46') { 840 }
    elseif ($release -ge [version]'1.2.38') { 839 } elseif ($release -ge [version]'1.2.37') { 834 } elseif ($release -ge [version]'1.2.36') { 832 } elseif ($release -ge [version]'1.2.35') { 826 } elseif ($release -ge [version]'1.2.34') { 820 } elseif ($release -ge [version]'1.2.22') { 817 } elseif ($release -ge [version]'1.2.17') { 815 } elseif ($release -ge [version]'1.2.15') { 814 } else { 806 }
$compareChoices = $release -ge [version]'1.2.7'
$compareHarvest = $release -ge [version]'1.2.8'

function Assert-JournalEvidence([string]$Folder, [string]$File, [string]$Expected) {
    $evidence = Get-Item -LiteralPath (Join-Path $Folder $File) -Force
    if ($evidence -isnot [IO.FileInfo] -or $evidence.LinkType -or
        ($evidence.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Expected an ordinary $File in the journal report directory."
    }
    if ((Get-FileHash -Algorithm SHA256 -LiteralPath $evidence.FullName).Hash -cne $Expected) {
        throw "Review changed evidence in $($evidence.FullName)."
    }
}

function Read-JournalReport([string]$Path, [switch]$Previous) {
    # Validate the path before looking up any files. Reject links at every level.
    $full = [IO.Path]::GetFullPath($Path, $PWD.ProviderPath)
    $relative = [IO.Path]::GetRelativePath($root, $full)
    if ($relative -notmatch '\Aobj[\\/]verify-[a-f0-9]{32}[\\/]build[\\/]story-ids\.tsv\z') {
        throw 'Expected a local obj/verify-*/build/story-ids.tsv from Build.ps1.'
    }
    $cursor = $root
    foreach ($part in $relative -split '[\\/]') {
        $cursor = Join-Path $cursor $part
        $entry = Get-Item -LiteralPath $cursor -Force
        if ($entry.LinkType -or ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw 'Journal reports cannot use linked files or directories.'
        }
    }
    # Identical phase names must not hide a removed item, choice or harvest method.
    if ($compareChoices) {
        Assert-JournalEvidence $entry.DirectoryName 'order-choices.tsv' '10CF46A2E4A667A6AC2AADE02482660BAFC9B7484E1850D3A56D8DD08FD14F86'
    }
    if ($compareHarvest) {
        $harvestHash = if ($Previous -and $release -lt [version]'1.2.28') {
            '27D44A37FDABD0836A9F05596730C479740B05CF08D23B34BE086E336F047D6D'
        } else { '367571FB3F7078EDE90FF34932D59F3D4852EDCA2B6033BE9EEFCFC7489DE6BB' }
        Assert-JournalEvidence $entry.DirectoryName 'harvest-evidence.tsv' $harvestHash
        if ($Previous) {
            # Pin event IDs, trigger evidence and counter shapes in the reference as well.
            Assert-JournalEvidence $entry.DirectoryName 'story-ids.tsv' ($reportHashes[$Baseline])
        } elseif ($Baseline -cin 'v1.3.9','v1.3.24') {
            Assert-JournalEvidence $entry.DirectoryName 'story-ids.tsv' $claireReviewHash
        }
    }
    $header = 'Source','Pack','Id','Class','Map','After','Starts','Ends','Next','Flags','ExampleRoute','Shape','BoardRoute' -join [char]9
    $lines = [IO.File]::ReadAllLines($cursor, [Text.UTF8Encoding]::new($false,$true))
    if ($lines[0] -cne $header) { throw 'Expected the 13-column journal report header.' }
    $rows = [Collections.Generic.SortedDictionary[string,object]]::new([StringComparer]::Ordinal)
    for ($i = 1; $i -lt $lines.Length; $i++) {
        $f = $lines[$i].Split([char]9)
        if ($f.Length -ne 13 -or $f[0] -cnotin 'Quest','Order','Event','UnmatchedHook' -or
            $f[2] -cnotmatch '\A[A-Za-z0-9_][A-Za-z0-9_.:-]{0,511}\z' -or
            $f[10] -cnotmatch '\A[A-Za-z][A-Za-z0-9]*(?:,[A-Za-z][A-Za-z0-9]*)*\z' -or
            $f[12] -cnotmatch '\A[A-Za-z]*\z' -or ($f[0] -ceq 'Order') -ne [bool]$f[12]) {
            throw "Invalid journal row $i."
        }
        $rows.Add($f[0] + '/' + $f[2], $f)
    }
    return ,$rows
}

function Compare-JournalReports($Before, $After) {
    # Reproduce the selected StoryAudit fingerprint from the ordinal source and ID keys.
    $results = [Collections.Generic.List[string]]::new()
    $events = $pairs = 0
    foreach ($row in $Before.Values) {
        if ($row[0] -cin 'Order','Quest') { $results.Add(($row[0,2,10,12] -join [char]9)) }
        if ($row[0] -ceq 'Event') {
            $events++
            if ($row[10] -cin 'Grouped','Linked') { $pairs++ }
        }
    }
    $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData(
        [Text.Encoding]::UTF8.GetBytes(($results -join [char]10) + [char]10)))
    if ($hash -cne $journalHashes[$Baseline] -or
        $Before.Count -ne 1116 -or $events -ne 896 -or $pairs -ne $expectedPairs) {
        throw "Prior journal does not match the full $Baseline audit."
    }

    $lost = [Collections.Generic.List[string]]::new()
    $changes = 0
    $choices = '10','15','38','43','54','233104','384882','911526','528052','7771191','1590166','897405',
        '3219876','65360195','8185296','65360194','2000004','528013','75160140','75160208','75160200'
    foreach ($key in $Before.Keys) {
        $old = $Before[$key]
        $new = $After[$key]
        if (!$new) { $lost.Add("$key missing"); continue }
        $marker = $false
        if ($reportHashes.ContainsKey($Baseline)) {
            # Claire's four- and eight-heart scenes have a guaranteed earlier visit
            # across all known variants. Preserve every other field and event.
            if ($release -lt [version]'1.3.25' -and $key -cin 'Event/3219872','Event/3219874' -and !$old[5]) {
                $old = $old.Clone()
                $old[5] = if ($key -ceq 'Event/3219872') { '3219871' } else { '3219873' }
            }
            if ($release -lt [version]'1.3.10' -and $old[0] -ceq 'Event' -and $old[2] -cin $choices) {
                $old = $old.Clone()
                if ($old[2] -ceq '3219876' -and !$old[5]) { $old[5] = '3219875' }
                $old[9] = (($old[9].Split(',', [StringSplitOptions]::RemoveEmptyEntries) + 'optional') |
                    Sort-Object -CaseSensitive) -join ','
            }
            $wine = $Baseline -ceq 'v1.2.13' -and $key -ceq 'Order/Olivia' -and $new[10] -ceq 'FixtureDonate' -and
                $new[11] -ceq $old[11].Replace('Donate:Other:20:Custom_OliviaCellar:0','Donate:Group.wine_item:20:Custom_OliviaCellar:0')
            $party = $key -ceq 'Event/75160247' -and $old[9] -ceq 'multiple-rows,patch-condition' -and
                $new[9] -ceq 'multiple-rows,optional,patch-condition'
            $marker = $key -cin 'Event/9514263','Event/67363139','Event/67363138' -and $old[3] -ceq 'Entry' -and $new[3] -ceq 'ScriptOrRepeat' -and
                $new[9] -ceq ($old[9] + ',script-or-repeat').TrimStart(',') -and $new[10] -ceq 'Script'
            $fixed = @(0,1,2,4,5,6,7,8)
            if (($old[$fixed] -join [char]9) -cne ($new[$fixed] -join [char]9) -or
                ($old[3] -cne $new[3] -and !$marker) -or ($old[9] -cne $new[9] -and !$party -and !$marker) -or
                ($old[11] -cne $new[11] -and !$wine)) {
                $lost.Add("$key definition or counter shape changed")
            }
        } elseif ($old[1] -cne $new[1] -or ($old[4] -and $old[4] -cne $new[4])) { $lost.Add("$key pack or map changed") }
        # Each comma-separated result corresponds to one definition variant.
        # Compare board reviews independently, even for unresolved fulfillment.
        $left = $old[10].Split(',')
        $right = $new[10].Split(',')
        for ($i = 0; $i -lt [Math]::Max($left.Length, $right.Length); $i++) {
            $from = $left[$i]
            $to = $right[$i]
            if ($from -ceq $to) { continue }
            $change = "$key variant $($i+1) $from -> $to"
            Write-Output $change
            $changes++
            # The release audit pins the final result. The comparison can also
            # run against an identical report or an intermediate candidate.
            if ($release -ge [version]'1.2.49') { $lost.Add($change); continue }
            if ($key -ceq 'Event/6951319' -and $from -ceq 'LocalOnly' -and $to -ceq 'Grouped') { continue }
            if ($Baseline -ceq 'v1.2.48') { $lost.Add($change); continue }
            if ($key -cin 'Event/65360195','Event/65360196' -and $from -ceq 'NoDoor' -and $to -ceq 'Grouped') { continue }
            if ($key -ceq 'Event/65360193' -and $from -ceq 'NoDoor' -and $to -ceq 'Linked') { continue }
            if ($Baseline -ceq 'v1.2.47') { $lost.Add($change); continue }
            if ($key -ceq 'Event/015305930' -and $from -ceq 'NoDoor' -and $to -ceq 'Grouped') { continue }
            if ($Baseline -ceq 'v1.2.46') { $lost.Add($change); continue }
            if ($key -ceq 'Event/6663409' -and $from -ceq 'NoDoor' -and $to -ceq 'Grouped') { continue }
            if ($Baseline -cin 'v1.2.38','v1.2.39','v1.2.40','v1.2.41','v1.2.42','v1.2.43','v1.2.44','v1.2.45') { $lost.Add($change); continue }
            if ($key -cin 'Event/55134263','Event/65360186','Event/65360190' -and $from -ceq 'NoDoor' -and $to -ceq 'Grouped') { continue }
            if ($key -cin 'Event/55134259','Event/55134260' -and $from -ceq 'NoDoor' -and $to -ceq 'Linked') { continue }
            if ($marker -and $key -ceq 'Event/67363138' -and $from -ceq 'NoDoor') { continue }
            if ($Baseline -ceq 'v1.2.37') { $lost.Add($change); continue }
            if ($key -ceq 'Event/908079' -and $from -ceq 'NoDoor' -and $to -ceq 'Grouped') { continue }
            if ($key -ceq 'Event/1925178' -and $from -ceq 'NoDoor' -and $to -ceq 'Linked') { continue }
            if ($marker -and $from -cin 'NoDoor','LocalOnly' -and $to -ceq 'Script') { continue }
            if ($Baseline -ceq 'v1.2.36') { $lost.Add($change); continue }
            if ($key -cin 'Event/3691373','Event/3691374','Event/3691375','Event/3691376','Event/SVE.Scarlett.10heart.p2','Event/SVE.Scarlett.14heart.p2' -and
                $from -ceq 'NoDoor' -and $to -ceq 'Grouped') { continue }
            if ($Baseline -ceq 'v1.2.35') { $lost.Add($change); continue }
            if ($key -cin 'Event/1000037','Event/1000007','Event/7776008','Event/908077','Event/1111200','Event/908076' -and
                $from -ceq 'NoDoor' -and $to -ceq 'Grouped') { continue }
            if ($Baseline -ceq 'v1.2.34') { $lost.Add($change); continue }
            if ($key -cin 'Event/75160247','Event/75160385','Event/75160442' -and $from -ceq 'NoDoor' -and $to -ceq 'Grouped') { continue }
            if ($Baseline -in 'v1.2.32','v1.2.33') {
                $lost.Add($change)
                continue
            }
            if ($key -ceq 'Order/RSV.UntimedSpecialOrder.DaiaQuest' -and $from -ceq 'PartialForageDonate' -and $to -ceq 'FixtureForest') { continue }
            if ($Baseline -in 'v1.2.30','v1.2.31') {
                $lost.Add($change)
                continue
            }
            if ($to -ceq 'FixtureCollectionBox' -and (
                ($key -cin 'Order/Gus','Order/Evelyn' -and $from -ceq 'PartialHarvestDonate') -or
                ($key -cin 'Order/Pam','Order/Gunther','Order/Robin','Order/Willy','Order/Susan' -and $from -ceq 'PartialMachineDonate') -or
                ($key -ceq 'Order/Linus' -and $from -ceq 'PartialPot'))) { continue }
            if ($Baseline -eq 'v1.2.29') {
                $lost.Add($change)
                continue
            }
            if ($key -ceq 'Order/QiChallenge4' -and $from -ceq 'PartialDonate' -and $to -ceq 'FixtureShards') { continue }
            if ($key -ceq 'Order/RSV.SpecialOrder.AguarGeodes' -and $from -ceq 'RandomPartialDonate' -and $to -ceq 'RandomGeodes') { continue }
            if ($Baseline -eq 'v1.2.28') {
                $lost.Add($change)
                continue
            }
            if ($key -ceq 'Order/Pierre' -and $from -ceq 'PartialDonate' -and $to -ceq 'FixtureVegetables') { continue }
            if ($Baseline -eq 'v1.2.27') {
                $lost.Add($change)
                continue
            }
            if ($key -ceq 'Order/RSV.SpecialOrder.LolaRings' -and $from -ceq 'PartialDonate' -and $to -ceq 'FixtureRings') { continue }
            if ($Baseline -eq 'v1.2.26') {
                $lost.Add($change)
                continue
            }
            if ($key -ceq 'Order/Wizard' -and $from -ceq 'FixtureDeliver' -and $to -ceq 'FixtureDrop') { continue }
            if ($key -ceq 'Order/Wizard2' -and $from -ceq 'PartialDeliver' -and $to -ceq 'FixtureDrop') { continue }
            if ($Baseline -in 'v1.2.24','v1.2.25') {
                $lost.Add($change)
                continue
            }
            if ($key -ceq 'Order/QiChallenge6' -and $from -ceq 'OpenOther' -and $to -ceq 'FixtureFood') { continue }
            if ($Baseline -eq 'v1.2.23') {
                $lost.Add($change)
                continue
            }
            if ($key -ceq 'Order/QiChallenge3' -and $from -ceq 'OpenOther' -and $to -ceq 'FixtureScore') { continue }
            if ($Baseline -eq 'v1.2.22') {
                $lost.Add($change)
                continue
            }
            if ($key -ceq 'Order/RSV.UntimedSpecialOrder.SpiritRealmFlames' -and $from -ceq 'OpenCollection' -and $to -ceq 'FixtureFlames') { continue }
            if ($from -ceq 'NoDoor' -and $to -ceq 'Grouped' -and $key -cin 'Event/75160200','Event/75160202') { continue }
            if ($Baseline -eq 'v1.2.21') {
                $lost.Add($change)
                continue
            }
            if ($key -ceq 'Quest/72860003' -and $from -ceq 'ManualScript' -and $to -ceq 'FixtureShrine') { continue }
            if ($Baseline -eq 'v1.2.20') {
                $lost.Add($change)
                continue
            }
            if ($key -ceq 'Quest/130' -and $from -ceq 'Manual' -and $to -ceq 'FixtureTrade') { continue }
            if ($Baseline -eq 'v1.2.19') {
                $lost.Add($change)
                continue
            }
            if ($to -ceq 'FixtureGift' -and (($key -ceq 'Quest/25' -and $from -ceq 'Manual') -or
                ($key -ceq 'Order/QiChallenge7' -and $from -ceq 'OpenOther'))) { continue }
            if ($Baseline -eq 'v1.2.18') {
                $lost.Add($change)
                continue
            }
            if ($from -ceq 'Manual' -and (($key -ceq 'Quest/24' -and $to -ceq 'VisitMuseum') -or
                ($key -ceq 'Quest/31' -and $to -ceq 'VisitSearch'))) { continue }
            if ($Baseline -eq 'v1.2.17') {
                $lost.Add($change)
                continue
            }
            if ($from -ceq 'NoDoor' -and $to -ceq 'Grouped' -and $key -ceq 'Event/1000035') { continue }
            if ($Baseline -eq 'v1.2.16') {
                $lost.Add($change)
                continue
            }
            if ($Baseline -eq 'v1.2.15') {
                if ($from -ceq 'Manual' -and $to -ceq 'VisitPassage' -and $key -cin 'Quest/27','Quest/28') { continue }
                if ($from -ceq 'OpenStory' -and $to -ceq 'VisitJournal' -and $key -cin 'Quest/29','Quest/127') { continue }
                if ($from -ceq 'ManualPuzzle' -and $to -ceq 'VisitJournal' -and $key -ceq 'Quest/928000111') { continue }
                $lost.Add($change)
                continue
            }
            if ($Baseline -eq 'v1.2.14') {
                if ($from -ceq 'OpenDoor' -and $to -ceq 'FixtureDonate' -and $key -ceq 'Order/HenchmanHouseRepaired') { continue }
                if ($from -ceq 'NoDoor' -and $to -ceq 'Grouped' -and $key -cin 'Event/SVE.Henchman.2heart','Event/SVE.Henchman.10heart') { continue }
                if ($from -ceq 'LocalOnly' -and $to -ceq 'Grouped' -and $key -cin
                    'Event/1337728','Event/1337729','Event/1337730','Event/SVE.Henchman.4heart','Event/SVE.Henchman.6heart','Event/SVE.Henchman.8heart.p2') { continue }
                $lost.Add($change)
                continue
            }
            if ($Baseline -eq 'v1.2.13') {
                if ($wine -and $from -ceq 'OpenDoor' -and $to -ceq 'FixtureDonate') { continue }
                $lost.Add($change)
                continue
            }
            if ($Baseline -eq 'v1.2.12') {
                if ($from -ceq 'OpenDoor' -and $to -ceq 'VisitLocation' -and
                    $key -cin 'Quest/72860500','Quest/72860501','Quest/72860502') { continue }
                if ($from -ceq 'OpenDoor' -and $to -ceq 'VisitSearch' -and $key -ceq 'Quest/72861023') { continue }
                $lost.Add($change)
                continue
            }
            if ($Baseline -eq 'v1.2.11') {
                if ($from -ceq 'OpenCombat' -and $to -ceq 'FixtureHunt' -and $key -cin
                    'Order/Clint','Order/DesertFestivalMarlon1','Order/RSV.SpecialOrder.SlayViperial',
                    'Quest/15','Quest/72861006','Quest/72861007','Quest/72861014','Quest/72861015','Quest/72861021',
                    'Quest/9280004','Quest/928000121','Quest/928000131','Quest/928000141') { continue }
                $lost.Add($change)
                continue
            }
            if ($Baseline -eq 'v1.2.10') {
                if ($from -ceq 'PartialDonate') {
                    if ($key -ceq 'Order/RSV.UntimedSpecialOrder.DaiaQuest' -and $to -ceq 'PartialForageDonate') { continue }
                    if ($key -cin 'Order/Pam','Order/Robin','Order/Gunther','Order/Susan','Order/Willy' -and
                        $to -ceq 'PartialMachineDonate') { continue }
                }
                if ($key -ceq 'Order/RSV.UntimedSpecialOrder.HauntedGH' -and $from -ceq 'PartialHarvest' -and
                    $to -ceq 'FixtureSources') { continue }
                if ($key -cin 'Order/Robin2','Order/DesertFestivalMarlon3' -and
                    $from -ceq 'OpenCollection' -and $to -ceq 'RandomMachine') { continue }
                $lost.Add($change)
                continue
            }
            if ($Baseline -eq 'v1.2.9') {
                if ($from -ceq 'OpenCollection' -and $to -ceq 'FixturePot' -and
                    $key -cin 'Order/RSV.SpecialOrder.CleanUp','Order/RSV.SpecialOrder.CrabPot') { continue }
                # Linus retains the later donation. His collection is still partial.
                if ($from -ceq 'PartialDonate' -and $to -ceq 'PartialPot' -and $key -ceq 'Order/Linus') { continue }
                $lost.Add($change)
                continue
            }
            if ($Baseline -eq 'v1.2.8') {
                if ($from -ceq 'OpenMine' -and $to -ceq 'FixtureMine' -and
                    $key -cin 'Order/DesertFestivalMarlon2','Order/QiChallenge10','Order/QiChallenge5','Order/QiChallenge9') { continue }
                if ($from -ceq 'Manual' -and $to -ceq 'VisitCavern' -and $key -cin 'Quest/20','Quest/30') { continue }
                $lost.Add($change)
                continue
            }
            # Earlier counters can become testable while retaining the same handoff.
            if ($from -cmatch '^Partial(.+)$' -and $to -ceq ('Fixture' + $Matches[1])) { continue }
            if ($from -ceq 'OpenCollection' -and $to -ceq 'PartialHarvest') {
                if ($key -cne 'Order/RSV.UntimedSpecialOrder.HauntedGH') { $lost.Add($change) }
                continue
            }
            if ($old[11] -ceq $new[11]) {
                if ($from -ceq 'RandomPartialShip' -and $key -cin 'Order/Lewis','Order/Caroline' -and
                    ($to -ceq 'RandomHarvestShip' -or ($key -ceq 'Order/Caroline' -and $to -ceq 'RandomPartialHarvestShip'))) { continue }
                if ($from -ceq 'PartialDonate' -and $to -ceq 'PartialHarvestDonate' -and
                    $old[11] -cmatch '^Variant,Collect:[^,]+,Donate:[^,]+$') { continue }
            }
            if ($from -cmatch '^RandomPartial(.*)$' -and $to -ceq ('Random' + $Matches[1])) { continue }
            if ($from -cin 'Grouped','Linked' -or $from -cmatch '^(Visit|Fixture|Partial|Random)') {
                $lost.Add($change)
            }
        }
        if ($old[12] -cne $new[12]) {
            $change = "$key posting $($old[12]) -> $($new[12])"
            Write-Output $change
            $changes++
            if ($key -cmatch '^Order/DesertFestivalMarlon[123]$' -and $old[12] -ceq 'OpenPosting' -and $new[12] -ceq 'Review') { continue }
            if ($reportHashes.ContainsKey($Baseline) -or $old[12] -cin 'Review','Script') { $lost.Add($change) }
        }
    }
    foreach ($key in $After.Keys) {
        if (!$Before.ContainsKey($key)) {
            Write-Output "$key added $($After[$key][10]) posting $($After[$key][12])"
            if ($release -ge [version]'1.2.9') { $lost.Add("$key unexpected addition") }
        }
    }
    Write-Output "Synthetic report comparison across $($Before.Count) previous IDs. $changes changed phases or postings."
    if ($lost.Count) { throw "Review lost examples or unexpected changes across reports. $($lost -join ', ')" }
}
$env:DOTNET_CLI_HOME = Join-Path $root '.tools'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_NOLOGO = 'true'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
$work = Join-Path $root "obj/load-$([guid]::NewGuid().ToString('N'))"
[void][IO.Directory]::CreateDirectory($work)
$prior = Join-Path $work 'baseline'
$archive = Join-Path $work 'source.zip'
$expectedCommit = switch ($Baseline) {
    default { $sameJournal[$Baseline] }
    'v1.2.61' { '63b7929d159ec0f29c07795e91c5c3ae1165db20' }
    'v1.2.60' { 'afa8ba81ce446b98ef775ef13da20143167edc09' }
    'v1.2.59' { 'e97659846eaa19b9eb536f2e134a74346e2921ef' }
    'v1.2.58' { 'c8ec340be7ede44566fcb8f0ffa364558e17e585' }
    'v1.2.57' { 'de5346cdbe224300ce47c2866162c7dca5c671bf' }
    'v1.2.56' { 'c5ec219190197206ed1881ac8002ca4a14275ba9' }
    'v1.2.55' { 'ff62a1d517d733bffc8cb2807995694c6fcd392f' }
    'v1.2.54' { 'f82ef5f302fc0746efebabc9508a230bf195e76e' }
    'v1.2.53' { 'a6838ce511811f749683a8441021ac7dd7407de1' }
    'v1.2.52' { '30576508a1b0322793204f4822ccf9a5d08b99ac' }
    'v1.2.51' { 'd2856457fa1ee3036b7c433d3dee106acc0641e3' }
    'v1.2.50' { '2561142a92ef553d4f6bc324e5592f3914363127' }
    'v1.2.49' { '73b72c60132db5f87eed0bc3586bb23458256944' }
    'v1.2.48' { '2e6f6d1cb6d9dc80ffd3dcc2b0b276403223068c' }
    'v1.2.47' { '968fe444c00d1574a8818a1484003a4671b10078' }
    'v1.2.46' { '15f6857cd310ea853ec30aaf8748643d8b8aafbb' }
    'v1.2.45' { '733e986a0eacc44795f51fca860303926faac855' }
    'v1.2.44' { 'c623a505c83bbd0c5e51838ac5484bacd0519c43' }
    'v1.2.43' { 'b8475c98e567e634abbeb952c20c6d5433327ef2' }
    'v1.2.42' { 'ae138c3a0a7af4cb20ba76c840950b10656526eb' }
    'v1.2.41' { '6a4d73a20b782fd6323599deb757cff92c44061e' }
    'v1.2.40' { '7866c98d54aeb463b8fb5df18492f25eb0900354' }
    'v1.2.39' { 'ed7f40bd0d0659129b1f48240288f97225f5fabd' }
    'v1.2.38' { 'c84d4c165106b49a1b5a749c7f8da026d88de2db' }
    'v1.2.37' { '36bf02d7e9e048f8dbe58383b3c3dd5798c8968b' }
    'v1.2.36' { '4af52eb98d088de06fc7d039c16b79094d459052' }
    'v1.2.35' { '0982c17b38eb12b46606ae9fc86b4cfc5961fe6c' }
    'v1.2.34' { 'd49a1777e03009f3782554907ac7e472accc04c9' }
    'v1.2.33' { '603717ed6a883cca24cd575a256268fec50760b7' }
    'v1.2.32' { 'fdd533f1dbf6c46ac15ce1c4f4f76b8636d103ea' }
    'v1.2.31' { '20e459621c1713f2ea4be036f520ba27fdefddf9' }
    'v1.2.30' { '1b39b529b7da9a260eaa81458d42eebbd22849c8' }
    'v1.2.29' { '93f06a3733504daff39ab677dc92f9f6ecaee9f3' }
    'v1.2.28' { '26e371c3ec1b90d816accd0eb18842d5785ecb1d' }
    'v1.2.27' { 'faedbf4fadede27c18254a574d4b1a846b997002' }
    'v1.2.26' { '5ab337b0621dc55b7d5c41128d661be33cd8a122' }
    'v1.1.1' { '2dc68fe1b8634a779a2cd4da743225cd78bd7d91' }
    'v1.2.0' { 'c93f5b92f5c0045b20b17a2950693a8ccdb9654d' }
    'v1.2.1' { '486c89cca82a558e651781729c4966ba16d0ae3d' }
    'v1.2.2' { '6c9a4f33dde7e2ca11c5ca801fbccf3fee698302' }
    'v1.2.3' { 'ee833ed7d05c86c1d7c558a5fdeaf7527eb28357' }
    'v1.2.4' { 'e2c083915acd76136df6b52c6601ca5455521b29' }
    'v1.2.5' { '6e55a92989e98a005a3a88e32a3e53cec79391a2' }
    'v1.2.6' { '4fa5af1405f3772e1a533a295d5ab0b44615edf6' }
    'v1.2.7' { '7d19bde74b5ec09a9a3d7d512847d0f74793148e' }
    'v1.2.8' { '61c46ed8a33a408efd68bd08c3fad9f7375e5db7' }
    'v1.2.9' { '26156f0830095ae5c8727506e04793b90880578b' }
    'v1.2.10' { '0c3c57bd60f51b2d789fa8ff6e41aae64af6cc31' }
    'v1.2.11' { '27a3784c1a26caad79366300ce9cb1972393a076' }
    'v1.2.12' { 'c1a1dbb07b18445c7d0e1d7e92a10d337ed41e08' }
    'v1.2.13' { 'b4cb82959b422262ef545aefba8448cf8e106359' }
    'v1.2.14' { '199e56878ba9b7d7739de2a24c507a8781099530' }
    'v1.2.15' { '52a37261ed863d0b4f4937798bb14f367bf483b4' }
    'v1.2.16' { '6dab4dce2b0a06708558760f346d45b9e3995d97' }
    'v1.2.17' { 'e4513a23db679d10053619545372ab067e4c6621' }
    'v1.2.18' { '891239ce410fd9c2ba1f361a7506fc1e0a041b67' }
    'v1.2.19' { 'e9cb85039b0cc00580d28bf7d3646f8c4a006c13' }
    'v1.2.20' { '61e3ae6c6993ddcbf27336214a03d9f7aab71e93' }
    'v1.2.21' { 'ad102c375f82e2f3f7a9b7560f44a120806460f0' }
    'v1.2.22' { 'd45f2403ff026c44aa983e830c23b94c998bc7f1' }
    'v1.2.23' { 'd2d26dec7e29af234f58aed04ea4d21054d3df64' }
    'v1.2.24' { 'a797a6aba0f038684048005ae2326da2942a67c7' }
    'v1.2.25' { 'b5b27e2f26fa64c8ffda5f4a79a2667a9a060f75' }
}
$commit = git -C $root rev-parse "$Baseline^{commit}"
if ($LASTEXITCODE -or $commit -ne $expectedCommit) { throw 'Unrecognized baseline' }
if ($PriorJournal) {
    Compare-JournalReports (Read-JournalReport $PriorJournal -Previous) (Read-JournalReport $CurrentJournal)
    if ($compareChoices) { Write-Output "Both reports retain all 76 target slots from $Baseline." }
    if ($compareHarvest) {
        $before = [IO.File]::ReadAllLines((Join-Path (Split-Path $PriorJournal) 'harvest-evidence.tsv'))
        $after = [IO.File]::ReadAllLines((Join-Path (Split-Path $CurrentJournal) 'harvest-evidence.tsv'))
        foreach ($row in $before) {
            if ($row -cnotin $after) { throw "Lost harvest input from $Baseline." }
        }
        Write-Output "Retained $($before.Length-1) harvest inputs from $Baseline, current $($after.Length-1)."
    }
}
git -C $root archive --format=zip "--output=$archive" $expectedCommit Core Providers/Session.cs Providers/LiveWorld.cs
if ($LASTEXITCODE) { throw 'Could not export the baseline' }
Expand-Archive -LiteralPath $archive -DestinationPath $prior
& (Join-Path $PSScriptRoot 'FileBuild.ps1')
$project = Join-Path $PSScriptRoot 'Lifecycle/Lifecycle.csproj'
$builds = @{}
$compareScenes = $release -ge [version]'1.2.3'
foreach ($name in 'old','new') {
    $source = if ($name -eq 'old') { $prior } else { $root }
    $symbols = if ($compareScenes -and (Test-Path -LiteralPath (Join-Path $source 'Core/RidgeLanding.cs'))) { 'SCENES%3BREEF%3BVOLCANO%3BLANDING' }
        elseif ($compareScenes -and (Test-Path -LiteralPath (Join-Path $source 'Core/Volcano.cs'))) { 'SCENES%3BREEF%3BVOLCANO' }
        elseif ($compareScenes -and (Test-Path -LiteralPath (Join-Path $source 'Core/Reef.cs'))) { 'SCENES%3BREEF' }
        elseif ($compareScenes) { 'SCENES' }
        elseif ($name -eq 'old' -and $Baseline -ne 'v1.2.2') { 'BASELINE_PICKER' }
        else { 'CURRENT' }
    if (Test-Path -LiteralPath (Join-Path $source 'Core/RidgePond.cs')) { $symbols += '%3BRIDGEPOND' }
    if (Test-Path -LiteralPath (Join-Path $source 'Core/Emporium.cs')) { $symbols += '%3BEMPORIUM' }
    $out = Join-Path $work $name
    dotnet build $project -c Release --nologo -v:q -p:UseSharedCompilation=false "-p:CompanionSource=$source" "-p:DefineConstants=$symbols" --artifacts-path "$out/artifacts" -o "$out/bin"
    if ($LASTEXITCODE) { throw "Build failed for $name" }
    $builds[$name] = Join-Path $out 'bin/Lifecycle.dll'
}
function Get-LoadMedian([double[]]$Values) {
    [Array]::Sort($Values)
    return $Values[[int][Math]::Floor($Values.Length / 2)]
}
foreach ($mode in 'panel','guide','all') {
    $samples = @{old=@(); new=@()}
    $expected = $null
    for ($i = 0; $i -lt $Rounds; $i++) {
        $order = if ($i % 2) { 'new','old' } else { 'old','new' }
        foreach ($name in $order) {
            $row = dotnet $builds[$name] --loading $mode
            if ($LASTEXITCODE) { throw "Benchmark failed for $name, $mode" }
            $cells = $row.Split('|')
            if ($cells.Count -ne 9 -or $cells[0] -ne $mode) { throw "Invalid measurement $row" }
            if ($null -eq $expected) { $expected = $cells[8] }
            if ($expected -cne $cells[8]) { throw "Task results differ for $name, $mode" }
            $samples[$name] += ,$cells
            Add-Content -LiteralPath (Join-Path $work 'samples.txt') -Value "$name|$row"
        }
    }
    $labels = 'first ms','final ms','first work ms','total work ms','longest tick ms','first tick','final tick'
    for ($n = 1; $n -le 7; $n++) {
        $before = foreach ($record in $samples.old) { [double]$record[$n] }
        $after = foreach ($record in $samples.new) { [double]$record[$n] }
        $a = Get-LoadMedian $before
        $b = Get-LoadMedian $after
        Write-Output ('{0} {1}   {2} -> {3}   {4:F2}x' -f $mode,$labels[$n-1],$a,$b,($a/$b))
    }
}
Write-Output "Matched task IDs and order over $Rounds pairs per profile. Measurements at $work"
if ($Baseline -ne 'v1.1.1') {
    $samples = @{old=@(); new=@()}
    $expected = $null
    for ($i = 0; $i -lt $Rounds; $i++) {
        $order = if ($i % 2) { 'new','old' } else { 'old','new' }
        foreach ($name in $order) {
            $row = dotnet $builds[$name] --loading routes
            if ($LASTEXITCODE) { throw "Route comparison failed for $name" }
            $cells = $row.Split('|')
            if ($cells.Count -ne 6) { throw "Invalid measurement $row" }
            if ($null -eq $expected) { $expected = $cells[2]; $appointments = $cells[3] }
            if ($expected -cne $cells[2]) { throw "Route results differ for $name" }
            if ($Baseline -ne 'v1.2.0' -and $appointments -cne $cells[3]) { throw "Appointments differ for $name" }
            if ($name -eq 'new' -and ($cells[4] -ne '2' -or $cells[5] -ne 'True')) { throw "Missed feasible appointment in $row" }
            $samples[$name] += ,$cells
            Add-Content -LiteralPath (Join-Path $work 'routes.txt') -Value "$name|$row"
        }
    }
    foreach ($name in 'old','new') {
        $times = foreach ($record in $samples[$name]) { [double]$record[0] }
        $allocations = foreach ($record in $samples[$name]) { [double]$record[1] }
        Write-Output ('{0} 8-stop chest search {1:F3} ms, {2:N0} bytes, route {3}, separate appointment case {4}' -f
            $name,(Get-LoadMedian $times),(Get-LoadMedian $allocations),$expected,$samples[$name][0][3])
        Write-Output ("{0} stops on pickup day {1}/2, protected closing door among twelve visits {2}" -f
            $name,$samples[$name][0][4],$samples[$name][0][5])
    }
}
if ($compareScenes) {
    foreach ($name in 'old','new') {
        Write-Output "$name example-map coverage"
        dotnet $builds[$name] --doors
        if ($LASTEXITCODE) { throw "Door comparison failed for $name" }
    }
    $previous = Import-Csv -LiteralPath (Join-Path $work 'old/bin/scene-doors.tsv') -Delimiter "`t"
    $current = Import-Csv -LiteralPath (Join-Path $work 'new/bin/scene-doors.tsv') -Delimiter "`t"
    $byId = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
    $oldPairs = $newPairs = 0
    foreach ($item in $current) {
        $byId.Add($item.Id, $item)
        if ($item.Result -cin 'Grouped','Linked') { $newPairs++ }
    }
    $added = 0
    $reordered = 0
    foreach ($item in $previous) {
        $next = $byId[$item.Id]
        if (!$next -or $item.Pack -cne $next.Pack -or $item.ExampleMap -cne $next.ExampleMap -or $item.Origin -cne $next.Origin) {
            throw "Review changes to $($item.Id)"
        }
        if ($item.Result -cin 'Grouped','Linked') { $oldPairs++ }
        # A new pairing elsewhere must not mask a lost visit. Linked pairs use
        # separate floors and cannot safely assume a handoff in a private room.
        if (($item.Result -cin 'Grouped','EntryOrder' -and $next.Result -cne 'Grouped') -or
            ($item.Result -ceq 'Linked' -and $next.Result -cne 'Linked')) { throw "Lost visit $($item.Id)" }
        if ($item.Result -eq 'EntryOrder' -and $next.Result -eq 'Grouped') { $reordered++ }
        if ($item.Result -in 'NoDoor','LocalOnly','NoWalk' -and $next.Result -in 'Grouped','Linked') { $added++ }
    }
    if ($release -ge [version]'1.2.4' -and ($previous.Count -ne 896 -or $oldPairs -ne $expectedPairs -or $newPairs -lt $expectedPairs)) {
        throw "Review $Baseline coverage. Expected $expectedPairs paired out of 896 examples, found $oldPairs out of $($previous.Count), current $newPairs."
    }
    Write-Output "Matched $($previous.Count) earlier IDs. $added new example pairs, $reordered corrected entrance orders, $($current.Count - $previous.Count) new IDs."
    Write-Output "Grouped or linked examples $oldPairs -> $newPairs"
}
