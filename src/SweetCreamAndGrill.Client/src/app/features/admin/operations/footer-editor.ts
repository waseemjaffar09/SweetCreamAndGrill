import {Component,computed,signal} from '@angular/core';
import {FormBuilder,ReactiveFormsModule} from '@angular/forms';
import {MatSlideToggleModule} from '@angular/material/slide-toggle';
import {CustomerFooter} from '../../../layouts/customer-footer';
import {FooterLink,footerDefaults,externalUrl,footerUrl,platforms,visibility} from '../../../layouts/footer-content';
@Component({selector:'scg-footer-editor',imports:[ReactiveFormsModule,MatSlideToggleModule,CustomerFooter],template:`
<div class="stack"><p>Preview only. Publishing is unavailable until persistent footer settings are enabled. Leaving this page discards this draft.</p>
<form [formGroup]="form" class="panels"><section class="card"><h2>Footer content</h2><label>Tagline<input formControlName="tagline" maxlength="160"></label><label>Short description<textarea formControlName="description" maxlength="600"></textarea></label><label>Copyright text<input formControlName="copyright" maxlength="180"></label></section>
<section class="card" formGroupName="social"><h2>Social media</h2>@for(p of platforms;track p){<label>{{p}} URL<input type="url" [formControlName]="p" maxlength="2048">@if(draft().social[p]&&!external(draft().social[p])){<small>Enter an absolute HTTPS URL without credentials.</small>}</label>}</section>
<section class="card"><h2>Legal links</h2><label>Privacy Policy URL<input formControlName="privacy" maxlength="2048"></label><label>Terms and Conditions URL<input formControlName="terms" maxlength="2048"></label>@if((draft().privacy&&!safe(draft().privacy))||(draft().terms&&!safe(draft().terms))){<p role="status">Use a valid HTTPS URL or approved customer route.</p>}</section>
<section class="card" formGroupName="show"><h2>Section visibility</h2>@for(v of visibility;track v){<p><mat-slide-toggle [formControlName]="v">{{v}}</mat-slide-toggle></p>}</section>
<section class="card" formArrayName="links"><h2>Quick links</h2>@for(row of form.controls.links.controls;track row;let i=$index){<fieldset [formGroupName]="i"><legend>Link {{i+1}}</legend><label>Label<input formControlName="label" maxlength="80"></label><label>Destination<input formControlName="destination" maxlength="2048"></label><label>Display order<input type="number" formControlName="order" min="0" step="1"></label><mat-slide-toggle formControlName="active">Active</mat-slide-toggle>@if(!safe(row.controls.destination.value)||!row.controls.label.value.trim()){<small>Enter a label and valid destination to preview this link.</small>}<button type="button" (click)="form.controls.links.removeAt(i)">Remove link</button></fieldset>}<button type="button" [disabled]="form.controls.links.length>=20" (click)="add()">Add link</button></section></form>
<section class="card"><h2>Live preview</h2><div inert><scg-footer [content]="draft()"/></div></section><div class="form-actions"><span role="status">{{changed()?'Unpublished changes':'No changes'}}</span><button class="btn" disabled>Save Changes</button><button type="button" [disabled]="!changed()" (click)="discard()">Discard Changes</button></div></div>`,styles:[`:host{display:block;padding-block:20px}.panels{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,290px),1fr));gap:20px;align-items:start}fieldset{display:grid;gap:8px;margin-block:12px;padding:12px;border:1px solid var(--admin-line);border-radius:8px}`]})
export class FooterEditor {
 private fb=new FormBuilder().nonNullable;private defaults=footerDefaults();readonly platforms=platforms;readonly visibility=visibility;readonly external=externalUrl;readonly safe=footerUrl;
 private row(v:FooterLink){return this.fb.group(v);}
 readonly form=this.fb.group({...this.defaults,social:this.fb.group(this.defaults.social),show:this.fb.group(this.defaults.show),links:this.fb.array(this.defaults.links.map(v=>this.row(v)))});
 readonly draft=signal(this.form.getRawValue());readonly changed=computed(()=>JSON.stringify(this.draft())!==JSON.stringify(this.defaults));
 constructor(){this.form.valueChanges.subscribe(()=>this.draft.set(this.form.getRawValue()));}
 add(){this.form.controls.links.push(this.row({label:'',destination:'',active:true,order:this.form.controls.links.length+1}));}
 discard(){this.form.controls.links.clear();for(const link of this.defaults.links)this.form.controls.links.push(this.row(link));this.form.reset(this.defaults);}
}
