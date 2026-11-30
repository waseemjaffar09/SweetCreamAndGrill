import {Component,input,signal} from '@angular/core';
import {LucideUtensils} from '@lucide/angular';
import {Warning} from './menu-api';
@Component({selector:'scg-product-image',imports:[LucideUtensils],styles:`:host{display:grid;place-items:center;overflow:hidden;background:var(--scg-alt);border-radius:var(--scg-md);color:var(--scg-muted)}img{width:100%;height:100%;object-fit:cover}svg{width:32px;height:32px;stroke-width:1.5}`,template:`@if(src() && failed()!==src() && !alt().startsWith('Development placeholder for ')){<img loading="lazy" [src]="src()" [alt]="alt()" (error)="failed.set(src())">} @else {<span role="img" aria-label="Product photograph unavailable"><svg lucideUtensils aria-hidden="true"></svg></span>}`})
export class ProductImage {src=input.required<string|null>();alt=input.required<string>();failed=signal<string|null>(null);}
@Component({selector:'scg-allergen-info',template:`<h3>Allergen information</h3>@if(warnings().length){<ul>@for(w of warnings();track w.allergenId){<li>{{w.mayContain?'May contain':'Contains'}}: {{w.name}}</li>}</ul>} @else {<p>Allergen information has not been supplied or verified. Please contact the restaurant before ordering.</p>}`})
export class AllergenInfo {warnings=input.required<Warning[]>();}
