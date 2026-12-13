# DotNetNote 11.0 - 닷넷노트 11.0

ASP.NET Core 11.0 개발, 강의, 집필 소스 모음

`ASP.NET & Core를 다루는 기술` 책의 닷넷코어 파트 소스 결과물

https://www.dotnetnote.com 사이트에서 실행결괴를 확인하세요.

DotNetNote 이름으로 만들어진 소스의 시작은 박용준 강사가 집필한 ASP.NET & Core를 다루는 기술 책의 .NET Core 파트의 최종 결과물로부터 계속 버전업되어

1.0 버전부터 현재 11.0 버전까지 업데이트가 되고 있습니다.

특별한 경우가 아니면 버전 업데이트에 맞는 수정만할 뿐이지, 새롭게 추가되는 기능은 없습니다.


## ASP.NET Core 11.0 전체 강의 소스

박용준 강사가 진행하는 ASP.NET Core 10.0 강의(이전 버전 포함)의 전체 소스는 현재 리포지토리에 들어 있습니다. 

ASP.NET Core 초기 버전부터 업그레이드한 소스이므로 Program.cs 파일과 Startup.cs 파일을 함께 존재합니다. 

.NET 8의 Top Level Statement를 사용하여 Program.cs 파일 하나만으로도 동일하게 구현할 수 있으니,

.NET 8 프로젝트 템플릿 이상을 사용하면 그 방법을 그대로 사용하면 됩니다. 

## 솔루션 구성

- `DotNetNote/DotNetNote.slnx`: 최신 ASP.NET Core 솔루션
- `DotNetNote/DotNetNote/`: MVC, Razor Pages, Blazor Server, Web API 웹 프로젝트
- `DotNetNote/DotNetNote.Models/`: 모델 및 데이터 액세스 프로젝트
- `DotNetNote/DotNetNote.SqlServer/`: SQL Server 데이터베이스 프로젝트
- `docs/DotNetNote.Docs/`: DocFX 문서

기존 프로젝트 템플릿별 실습 소스는 Git 커밋 이력에서 확인할 수 있습니다. 최신 실습은 위 솔루션을 기준으로 진행합니다.

## ASP.NET & Core를 다루는 기술 - 닷넷코어 파트 전체 소스

ASP.NET & Core를 다루는 기술 책의 닷넷코어 파트 전체 소스의 최신 버전은 현재 리포지토리에 적용되어 있습니다.

## 강의 데모 사이트: 닷넷노트닷컴

다음 링크를 통해서 현재 소스의 실제 실행되는 모양을 볼 수 있습니다.

https://www.dotnetnote.com

DotNetNote 사이트는 Azure Web App과 Azure SQL Database를 사용하여 운영됩니다.

제가 강의하는 ASP.NET Core MVC의 최종 목적은 

현재 리포지토리의 소스를 사용하여 다음 링크의 게시판을 만들 수 있는 능력을 키우는데 있습니다. 

https://www.dotnetnote.com/DotNetNote

## 구글 광고 제거

Layout.cshtml 파일에 들어있는 구글 광고 링크는 제거하셔도 됩니다. 

실험적으로 구글 광고를 도입하였으나, 데모 사이트라서, 한달에 커피 한 잔 값도 못 버네요...

## ASP.NET Core Fundamentals 강의 재생 목록

현재 소스를 제작하는 내용에 대한 유료 강좌는 다음 링크를 참고하세요. 

데브렉: 
http://www.devlec.com

## ASP.NET Core 1.x 버전의 DotNetNote는 다음 경로에 있습니다.
https://github.com/VisualAcademy/AspNetCoreBook

## ASP.NET Core 2.1 버전의 DotNetNote는 다음 경로에 있습니다.
https://github.com/VisualAcademy/DotNetNoteV21

## ASP.NET Core 3.1 버전의 DotNetNote는 다음 리포지토리에 있습니다.
https://github.com/VisualAcademy/DotNetNoteV31

## ASP.NET Core 5.0 버전의 DotNetNote는 다음 리포지토리에 있습니다.
https://github.com/VisualAcademy/DotNetNote.V5

## ASP.NET Core 6.0 버전의 DotNetNote는 다음 리포지토리에 있습니다.
https://github.com/VisualAcademy/DotNetNote.V6.0

## ASP.NET Core 7.0 버전의 DotNetNote는 다음 리포지토리에 있습니다.
https://github.com/VisualAcademy/DotNetNote.V7.0

## ASP.NET Core 8.0 버전의 DotNetNote는 다음 리포지토리에 있습니다.
https://github.com/VisualAcademy/DotNetNote.V8.0

## ASP.NET Core 9.0 버전의 DotNetNote는 다음 리포지토리에 있습니다.
https://github.com/VisualAcademy/DotNetNote.V9.0

## ASP.NET Core 10.0 버전의 DotNetNote는 다음 리포지토리에 있습니다.
https://github.com/VisualAcademy/DotNetNote.V10.0

## 마무리

제 책 및 강의에 관심 가져주셔서 이곳까지 오신 분들께 감사드립니다.

