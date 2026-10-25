# EmulationStation API Endpoints

## Misc APIS

- GET `/caps`
  - _capability info_
- GET `/isIdle`
- GET `/runningGame`
- GET `/restart`
- GET `/quit`
- GET `/emukill`
- GET `/reloadgames`
- POST `/messagebox`
  - _body must contain the message text as text/plain_
- POST `/notify`
  - _body must contain the message text as text/plain_
- POST `/launch`
  - _body must contain the exact file path as text/plain_
- POST `/input`
  - _body must contain an input name (left, right, up, down, a, b...) as text/plain_

## System/Games APIS

- GET `/systems`
- GET `/systems/{systemName}`
- GET `/systems/{systemName}/logo`
- GET `/systems/{systemName}/games/{gameId}`
- GET `/systems/{systemName}/games/{gameId}/media/{mediaType}`
- POST `/systems/{systemName}/games/{gameId}`
  - _body must contain the game metadata to save as application/json_
- POST `/systems/{systemName}/games/{gameId}/media/{mediaType}`
  - _body must contain the file bytes to save. Content-type must be valid._

## Store APIs

- POST `/addgames/{systemName}`
  - _body must contain partial gamelist.xml file as application/xml_
- POST `/removegames/{systemName}`
- _body must contains partial gamelist.xml file as application/xml_

## File APIs

- GET `/resources/{path_relative_to_resources}`
  - _any file in resources_
- GET `/{path_relative_to_resources/services}`
  - _any other file in resources/services_
