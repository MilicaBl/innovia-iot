# Implementation

Jag har skapat två regler: 
Motion sensor med ”cooldown ” på en minut och skickas om värdet är större än 0.
Temperatur sensor med ”cooldown” på 5 minuter och threshold 28.

## Rules Engine 
Jag har inte gjort några ändringar i Rules.Engine för att få alerts skickade till klienten. Den enda ändringen jag gjorde var att lägga till en ny endpoint för att kunna ta bort regler som inte längre behövs. Detta görs genom att skicka det specifika Id – endpoint: DELETE /rules/{id:guid}. Den söker upp regeln baserat på ID, tar bort den ur databasen och returnerar 204 NoContent om borttagningen lyckas.

## RealtimeHub 
Jag har skapat en ny Signal R fuktion som tar emot ett Alert objekt från Rules Engine och skickar det till alla klienter i en specifik Grupp (tenantId). Detta gör att frontend direkt får information om nya larm utan att behöva anropa databasen. 

För att lösa problemet med de två metoder som finns i Signal R, där ena tar emot ett objekt som innehåller tenantId och den andra ett objekt som innehåller tenantSlug, och att klienten behöver gå med i en grupp först, gjorde jag så att jag anropade metoden GetTenantIdFromSlug direkt inifrån SignalR metoden för att hämta motsvarande ID. Jag insåg dock att det inte var en bra lösning eftersom ett databas anrop kan skapa fördröjning i en funktion som ska agera i realtid. 

För att lösa detta lät jag istället klienter gå med i två grupper, en baserad på slug och en på id. Det gör att de får information oavsett vilken identifierare som används. 

## Frontend
För att frontend applikationen ska kunna ta emot alerts har jag ändrad till realtimeConnection.invoke("JoinTenant", "innovia", tenantId). På så sätt  går innovia  med i båda grupperna. Eftersom jag har en alert för motion och en för temperatur kontrollerar jag först vilken typ det är och beroende på det skriver ut olika meddelanden i gränssnittet. 