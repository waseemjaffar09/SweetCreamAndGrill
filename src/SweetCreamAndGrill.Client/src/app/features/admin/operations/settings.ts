import {Component,HostListener,afterNextRender,signal,viewChild} from '@angular/core';
import {FooterEditor} from './footer-editor';
import {ReactiveFormsModule} from '@angular/forms';
import {RouterLink} from '@angular/router';
import {MatTabsModule} from '@angular/material/tabs';
import {MatSlideToggleModule} from '@angular/material/slide-toggle';
import {LucideStore,LucideImage,LucideClipboardList,LucideTruck,LucideCreditCard,LucideBanknote,LucideShoppingBag} from '@lucide/angular';
import {firstValueFrom} from 'rxjs';
import {Restaurant} from '../../../core/models/contracts';
import {Ops,Value} from './shared';
import {ImageUpload} from '../catalogue/image-upload';
import {AdminPageHeader,AdminStatusIndicator} from '../presentation';
import {sections,settingForm} from './settings-fields';
import {discardDraft} from '../../../shared/components/feedback';
interface Settings {version:string;settings:Record<string,Value>}
@Component({imports:[FooterEditor,ReactiveFormsModule,RouterLink,MatTabsModule,MatSlideToggleModule,AdminPageHeader,AdminStatusIndicator,LucideStore,LucideImage,LucideClipboardList,LucideTruck,LucideCreditCard,LucideBanknote,LucideShoppingBag],styleUrl:'./management.scss',templateUrl:'./settings.html'})
export class SettingsPage extends Ops {
  readonly sections=sections;readonly tabs=['General','Branding','Ordering','Fulfillment','Payment Methods','Website Footer'];readonly assets=['logo','banner'];private footer=viewChild(FooterEditor);
  readonly info=signal<Restaurant|null>(null);readonly config=signal<Settings|null>(null);readonly methods=signal<number[]|null>(null);
  readonly forms:Record<string,ReturnType<typeof settingForm>>={};private originals:Record<string,string>={};private versions:Record<string,Settings>={};private profileBase:Restaurant|null=null;
  constructor(){super();afterNextRender(()=>this.refresh());}
  changed(tab:string){return !!this.forms[tab]&&JSON.stringify(this.forms[tab].getRawValue())!==this.originals[tab];}
  hasDraft(){return !!this.footer()?.changed()||Object.keys(this.forms).some(t=>this.changed(t));}
  canLeave(){return !this.hasDraft()||discardDraft(this.dialog,'Leave without saving restaurant settings?');}
  @HostListener('window:beforeunload',['$event']) unloading(e:BeforeUnloadEvent){if(this.hasDraft()){e.preventDefault();e.returnValue='';}}
  refresh(){void this.run(async()=>{if(this.hasDraft()&&!await this.confirm('Discard unsaved settings?','Reload all sections from the restaurant.',{confirmLabel:'Discard Changes',cancelLabel:'Keep Editing',icon:'warning',severity:'warning'}))return;await this.read(true);this.footer()?.discard();});}
  private reset(tab:string){const r=this.info(),c=this.config();if(!r||!c||!sections[tab])return;
    const values:Record<string,Value>=tab==='General'?{name:r.name,description:r.description,email:r.email,phoneNumber:r.phoneNumber,...r.address}:c.settings;
    this.forms[tab]=settingForm(tab,values);this.originals[tab]=JSON.stringify(this.forms[tab].getRawValue());if(tab==='General')this.profileBase=r;else this.versions[tab]=c;
  }
  discard(tab:string){this.reset(tab);this.message.set('Changes discarded for this section.');}
  private async read(all=false,saved=''){const [r,c,m]=await Promise.all([this.get<Restaurant>('admin/restaurant'),this.get<Settings>('admin/restaurant/settings'),this.get<number[]>('payments/methods').catch(()=>null)]);this.info.set(r);this.config.set(c);this.methods.set(m);
    for(const tab of Object.keys(sections)){
      if(all||tab===saved||!this.changed(tab)){this.reset(tab);continue;}
      // Rebase a sibling draft only if none of its persisted fields changed.
      if(tab!=='General'&&sections[tab].every(s=>s.fields.every(f=>this.versions[tab].settings[f.key]===c.settings[f.key])))this.versions[tab]=c;
    }
  }
  save(tab:string){const f=this.forms[tab];if(!f||f.invalid||!this.changed(tab))return;void this.run(async()=>{const v=f.getRawValue();if(tab==='General'){const r=this.profileBase;if(!r)return;await this.guardSnapshot('admin/restaurant',r);const {name,description,email,phoneNumber,...address}=v;await this.write('PUT','admin/restaurant',{...r,name,description,email:email||null,phoneNumber,address});}else{const c=this.versions[tab];await this.write('PUT','admin/restaurant/settings',{version:c.version,settings:{...c.settings,...v}});}await this.read(false,tab);this.ctx.load(true);this.message.set('Changes saved for this section.');});}
  image(asset:string,remove:boolean){void this.run(async()=>{const path='restaurant/'+asset;if(remove){if(!await this.confirm('Remove '+asset+'?','Remove the current managed branding image.',{icon:'trash',severity:'danger'}))return;await this.write('DELETE','admin/'+path,null);}else if(!await firstValueFrom(this.dialog.open(ImageUpload,{disableClose:true,data:{path,replace:false,label:'Upload '+asset}}).afterClosed()))return;await this.read();this.ctx.load(true);this.message.set('Branding updated.');});}
}
