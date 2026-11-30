import { Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink, RouterOutlet } from '@angular/router';
@Component({imports:[RouterLink],template:`<section class="card"><p class="eyebrow">{{route.snapshot.data['section'] || 'Online ordering'}}</p><h1>{{route.snapshot.title}}</h1><p>{{route.snapshot.data['message'] || 'This feature is not available in the foundation preview.'}}</p><a routerLink="/menu">Back to menu</a></section>`})
export class RoutePage {route=inject(ActivatedRoute)}
@Component({imports:[RouterLink,RouterOutlet],template:`<header class="wrap"><a class="brand btn outline" routerLink="/menu">Sweet Cream &amp; Grill</a></header><main class="wrap" id="content" tabindex="-1"><router-outlet/></main>`})
export class PlainLayout {}
